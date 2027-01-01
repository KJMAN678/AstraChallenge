"""Offline regression tests. All remotes, hooks, and draft assets are disposable."""
import json
import os
from pathlib import Path
import plistlib
import shutil
import subprocess
import sys
import tempfile
import time
import unittest
from unittest.mock import patch

TOOLS = Path(__file__).resolve().parents[1] / 'Tools'
sys.path.insert(0, str(TOOLS))
import mac_build as build
import mac_publish as publish
import mac_release as release


class LocalTests(unittest.TestCase):
    def test_game_paths(self):
        for name in ['MacPreview/Program.cs', 'Lune/Assets/Scripts/Art/x.cs',
                     'Lune/Assets/Scripts/World/Sub/X.cs', 'Lune/Assets/Scripts/Play/Music.cs',
                     'MacPreview/Lune.entitlements', 'MacPreview/Music.mm', 'MacPreview/Lune.metal',
                     'MacPreview/Info.plist', 'MacPreview/packages.lock.json', 'Tools/build-mac.sh',
                     'Tools/mac_publish.py', 'Lune/Assets/Resources/Music/Night.ogg']:
            self.assertTrue(build.is_input(name), name)
        for name in ['README.md', 'docs/SimSpec.md', 'MacPreview/obj/junk.cs', 'MacPreview/notes.md',
                     'Lune/Assets/Scripts/Art/notes.md', 'Evidence/Courts/Fort.png',
                     'Lune/Assets/Editor/LuneBuild.cs', 'Builds/Lune.app']:
            self.assertFalse(build.is_input(name), name)

    def test_hardened_runtime_team(self):
        sample = ('Authority=Developer ID Application: Fixture\nTimestamp=Test\n'
                  'CodeDirectory v=20500 flags=0x10000(runtime)\nTeamIdentifier=EXAMPLE123\n')
        self.assertEqual(build.distribution_team(sample), 'EXAMPLE123')
        for missing in ('runtime', 'Timestamp=', 'Developer ID Application:', 'EXAMPLE123'):
            with self.assertRaises(RuntimeError):
                build.distribution_team(sample.replace(missing, ''))
        with tempfile.TemporaryDirectory() as directory:
            app = Path(directory)/'Lune.app'
            frameworks = app/'Contents/Frameworks'
            frameworks.mkdir(parents=True)
            (frameworks/'libhostfxr.dylib').touch()
            with patch.object(build,'verify'), patch.object(build,'run',
                    side_effect=[sample, sample.replace('EXAMPLE123','EXAMPLE456')]):
                with self.assertRaisesRegex(RuntimeError,'署名チームが異なります'):
                    build.distribution_check(app,ticket=False)

    def test_version_reservations(self):
        self.assertEqual(publish.choose_version('a', {}, [], {}, {}), 'v0.13.0')
        reserve = {'sha':'a', 'version':'v0.13.7'}
        tags = {'v0.13.6':'b'}
        self.assertEqual(publish.choose_version('c', {}, [reserve], tags, {}), 'v0.13.8')
        self.assertEqual(publish.choose_version('b', {}, [reserve], tags, {}), 'v0.13.6')
        self.assertEqual(publish.choose_version('a', reserve, [reserve], {'v0.13.8':'c'}, {}), 'v0.13.7')
        with self.assertRaises(RuntimeError):
            publish.choose_version('a', reserve, [reserve], {'v0.13.7':'c'}, {})

    def test_previous_app(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            dest = root/'Builds/Lune.app'
            candidate = root/'stage/Lune.app'
            previous = candidate.parent/'Previous.app'
            for app, value in ((dest, 'old'), (candidate, 'new')):
                (app/'Contents').mkdir(parents=True)
                (app/'Contents/Info.plist').write_bytes(plistlib.dumps(dict(CFBundleIdentifier=build.BUNDLE, value=value)))
            with patch.object(build, 'active', return_value=True):
                self.assertFalse(build.install(candidate, dest))
                self.assertEqual(build.info(dest)['value'], 'old')
            with patch.object(build, 'active', return_value=False), patch.object(build, 'verify', side_effect=RuntimeError):
                with self.assertRaises(RuntimeError):
                    build.install(candidate, dest)
                self.assertEqual(build.info(dest)['value'], 'old')
                self.assertEqual(build.info(candidate)['value'], 'new')
            with patch.object(build, 'active', return_value=False), patch.object(build, 'verify'):
                self.assertTrue(build.install(candidate, dest))
                self.assertEqual(build.info(dest)['value'], 'new')
                self.assertEqual(build.info(previous)['value'], 'old')

    def test_wrong_repository(self):
        with tempfile.TemporaryDirectory() as temp:
            release.git(temp, 'init', '-q')
            release.git(temp, 'remote', 'add', 'origin', 'https://example.invalid/other.git')
            with self.assertRaises(RuntimeError):
                release.configure(Path(temp))



class PublicationTests(unittest.TestCase):
    """Drive the actual draft protocol with an in-memory GitHub response set."""
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.config = {'gh':'gh-fixture'}
        self.sha = 'd' * 64
        self.job = dict(sha=self.sha)
        self.subject = publish.Release(self, self.job)
        self.subject.api = self.api
        self.subject.prepare = self.prepare
        self.subject.download_draft = self.download
        self.subject.check_archive = self.check
        self.tags = {'v0.13.0':'a'*64}
        self.current = {'v0.13.0':{'id':1,'tag_name':'v0.13.0','draft':False}}
        self.latest = 'v0.13.0'
        self.payload = b'previous'
        self.download_error = self.upload_error = self.corrupt = False
        self.prepared = self.uploaded = self.checked = 0
        self.prefix = self.subject.work
        self.old = dict(self.current['v0.13.0'])
        self.http = patch.object(build, 'run', side_effect=self.command)
        self.http.start()
        self.addCleanup(self.http.stop)

    def entries(self):
        return [self.job]

    def update(self, job, **data):
        job.update(data)

    def prepare(self):
        self.prepared += 1
        path = self.prefix/build.ZIP
        path.write_bytes(b'verified archive')
        self.job['digest'] = publish.sha256(path)
        return path

    def api(self, path, *flags):
        values = dict(a.split('=', 1) for a in flags if '=' in a)
        if path == 'git/ref/heads/main':
            return {'object':{'sha':self.sha}}
        if path.startswith('git/matching-refs/'):
            return [[dict(ref='refs/tags/'+k, object=dict(sha=v, type='commit')) for k,v in self.tags.items()]]
        if path == 'releases?per_page=100':
            return [list(self.current.values())]
        if path == 'git/refs':
            tag = values['ref'].split('/')[-1]
            self.assertNotIn(tag, self.tags)
            self.tags[tag] = values['sha']
            return {'object':{'sha':values['sha']}}
        if path == 'releases':
            self.assertEqual(values['draft'], 'true')
            tag = values['tag_name']
            self.assertNotIn(tag, self.current)
            self.current[tag] = dict(id=2, tag_name=tag, body=values['body'], draft=True, assets=[])
            return self.current[tag]
        if path == 'releases/2':
            release_record = self.current[self.subject.tag]
            if 'PATCH' in flags:
                self.assertEqual(values['draft'], 'false')
                self.assertTrue(release_record['draft'])
                release_record['draft'] = False
                if values['make_latest'] == 'true':
                    self.latest = self.subject.tag
            return release_record
        if path.startswith('releases/tags/'):
            return self.current[path.split('/')[-1]]
        raise AssertionError(path)

    def command(self, args, **_):
        if args[:3] == ['gh-fixture', 'release', 'upload']:
            self.uploaded += 1
            release_record = self.current[args[3]]
            self.assertTrue(release_record['draft'])
            self.assertNotIn('--clobber', args)
            if self.upload_error:
                raise RuntimeError('upload interrupted')
            self.payload = args[4].read_bytes()
            release_record['assets'].append(dict(id=5,name=build.ZIP,state='uploaded',size=len(self.payload)))
        elif args[0] == '/usr/bin/curl':
            self.assertIn('/releases/download/', args[-1])
            if self.download_error:
                raise RuntimeError('download interrupted')
            args[args.index('-o')+1].write_bytes(self.payload)
        else:
            raise AssertionError(args)

    def download(self, asset, dest):
        self.assertEqual(asset['id'], 5)
        dest.write_bytes(b'corrupt' if self.corrupt else self.payload)

    def check(self, path):
        self.checked += 1
        self.assertEqual(path.read_bytes(), b'verified archive')

    def test_interrupted_upload_reuses_draft(self):
        self.upload_error = True
        with self.assertRaisesRegex(RuntimeError, 'interrupted'):
            self.subject.execute()
        self.assertEqual(self.latest, 'v0.13.0')
        self.assertTrue(self.current['v0.13.1']['draft'])
        self.upload_error = False
        self.subject.execute()
        self.assertEqual(self.latest, 'v0.13.1')
        self.assertEqual(self.job['status'], 'published')
        self.assertEqual(self.current['v0.13.0'], self.old)

    def test_corrupt_draft_keeps_previous_latest(self):
        self.corrupt = True
        with self.assertRaisesRegex(RuntimeError, '一致しません'):
            self.subject.execute()
        self.assertEqual(self.latest, 'v0.13.0')
        self.assertTrue(self.current['v0.13.1']['draft'])
        self.corrupt = False
        self.subject.execute()
        self.assertEqual(self.uploaded, 1)

    def test_public_retry_is_read_only(self):
        self.download_error = True
        with self.assertRaisesRegex(RuntimeError, 'interrupted'):
            self.subject.execute()
        self.download_error = False
        self.subject.execute()
        self.assertEqual((self.prepared,self.uploaded,self.checked), (1,1,1))

    def test_old_retry_does_not_move_latest(self):
        self.job['version'] = 'v0.13.1'
        self.latest = 'v0.13.10'
        self.tags[self.latest] = 'b'*64
        self.current[self.latest] = dict(id=3, tag_name=self.latest, draft=False)
        self.subject.execute()
        self.assertEqual(self.latest, 'v0.13.10')
        self.assertFalse(self.current['v0.13.1']['draft'])

    def test_notary_retry_keeps_submission(self):
        self.subject.tag = 'v0.13.1'
        self.subject.validate = lambda app,ticket=True: None
        self.subject.check_archive = lambda archive:None
        uid = '12345678-aaaa-4444-bbbb-123456789012'
        with patch.object(publish, 'package'), patch.object(build, 'run'), \
                patch.object(publish, 'apple', side_effect=[{'id':uid},RuntimeError('offline'),
                                                            {'status':'Accepted'}]) as apple, \
                patch.object(publish, 'sha256', return_value='digest'):
            with self.assertRaisesRegex(RuntimeError,'offline'):
                self.subject.notarize(self.prefix)
            self.subject.notarize(self.prefix)
            self.assertTrue(self.job['accepted'])
            self.assertEqual([call.args[0] for call in apple.call_args_list],['submit','info','info'])

    def test_rejection_before_upload(self):
        self.subject.tag = 'v0.13.1'
        self.job['submission'] = 'a'
        with patch.object(publish, 'apple', return_value={'status':'Invalid'}), patch.object(build, 'run'):
            with self.assertRaisesRegex(RuntimeError, 'Invalid'):
                self.subject.notarize(self.prefix)
        self.assertFalse(self.job['submission'])
        self.assertEqual(self.job['rejected'], 'a')
        self.assertEqual(self.latest, 'v0.13.0')
        self.assertEqual(self.uploaded, 0)


# Replace only the external signing and hosting services in a temporary copy.
# The real hooks, git transport, commit export, queue, retries and CLI run.
FAKE_PUBLISH = """
class Release(Release):
    def api(self, path, *args):
        assert path == 'git/ref/heads/main'
        tip = build.run([GIT, 'ls-remote', 'origin', 'refs/heads/main'], cwd=self.root).split()[0]
        return {'object':{'sha':tip}}

    def execute(self):
        self.confirm_main()
        tag = choose_version(self.sha, self.job, self.queue.entries(), {}, {})
        self.step('test', version=tag)
        with tempfile.TemporaryDirectory(dir=self.work) as tmp:
            src = Path(tmp) / 'Source'
            export(self.root, self.sha, src)
            data = (src / 'MacPreview/Music.mm').read_text()
            if data == 'delay':
                time.sleep(1.0)
            if data == 'fail' and self.job['attempts'] == 1:
                raise RuntimeError('signing service offline')
            with (self.queue.state / 'result').open('a') as f:
                print(tag, data, file=f)
        self.queue.update(self.job, status='published', step='local test')
"""


class GitTests(unittest.TestCase):
    def git(self, *args, fail=False, cwd=None):
        return self.cmd(['/usr/bin/git', *args], fail=fail, cwd=cwd)

    def cmd(self, args, fail=False, cwd=None):
        process = subprocess.run(args, cwd=cwd or self.repo, env=self.env,
                                 capture_output=True, text=True, timeout=35)
        self.assertEqual(process.returncode != 0, fail, (args, process.stdout, process.stderr))
        return process.stdout.strip()

    def cli(self, *args, fail=False):
        return self.cmd(['./Tools/release-mac.sh', *args], fail=fail)

    def commit(self, content, name='MacPreview/Music.mm'):
        file = self.repo/name
        file.parent.mkdir(exist_ok=True)
        file.write_text(content)
        self.git('add', name)
        self.git('commit', '-qm', 'test')
        return self.git('rev-parse', 'HEAD')

    def install(self, fmt):
        self.bare = self.repo.parent/'remote.git'
        self.git('init', '--bare', '-q', '--initial-branch=main', '--object-format='+fmt, str(self.bare))
        self.git('init', '-q', '--initial-branch=main', '--object-format='+fmt)
        self.git('remote', 'add', 'origin', str(self.bare))
        self.state = self.repo/'.git/lune-release'
        # Only this temporary local URL is accepted, even if the test breaks.
        tools = self.repo/'Tools'
        tools.mkdir()
        for name in (*release.FILES, 'release-mac.sh'):
            shutil.copy2(TOOLS/name, tools/name)
        worker = tools/'mac_release.py'
        worker.write_text(worker.read_text().replace(
            "if url not in allowed or fetch not in allowed:",
            "if url != "+repr(str(self.bare))+" or url != fetch:"))
        with (tools/'mac_publish.py').open('a') as f:
            f.write(FAKE_PUBLISH)
        gh = tools/'gh'
        gh.write_text('#!/bin/sh\nexit 97\n')
        gh.chmod(0o700)
        self.env['PATH'] = str(tools) + ':/usr/bin:/bin:/usr/sbin:/sbin'
        self.cli('install')
        self.cli('install')

    def exercise(self, fmt):
        self.install(fmt)
        a = self.commit('first')
        self.git('push', '--dry-run', 'origin', 'main')
        self.git('push', 'origin', 'main:refs/heads/side')
        self.git('tag', 'test')
        self.git('push', 'origin', 'refs/tags/test')
        self.assertFalse((self.state/'jobs').exists())
        self.git('push', '-u', 'origin', 'main')
        self.assertIn('published', self.cli('wait', a))
        docs = self.commit('manual', 'README.md')
        self.git('push')
        self.assertIn('skipped', self.cli('wait', docs))
        self.cli('retry', docs, fail=True)
        self.cli('retry', a, fail=True)
        blocked = self.commit('rejected')
        reject = self.bare/'hooks/pre-receive'
        reject.write_text('#!/bin/sh\nexit 1\n')
        reject.chmod(0o700)
        self.git('push', fail=True)
        reject.unlink()
        self.assertFalse((self.state/'jobs'/(blocked+'.json')).exists())
        # Simulate a different machine pushing the very same object immediately
        # after the rejection. Fetching it must not consume the stale intent.
        self.git('-c', 'core.hooksPath=/dev/null', 'push', str(self.bare), 'main')
        self.git('fetch', 'origin')
        self.assertFalse((self.state/'jobs'/(blocked+'.json')).exists())
        failed = self.commit('fail')
        self.git('push')
        self.assertIn('signing service offline', self.cli('wait', failed, fail=True))
        self.assertEqual((self.state/'result').read_text(), 'v0.13.0 first\n')
        one = self.commit('delay')
        self.git('push', 'origin', 'HEAD:main')
        two = self.commit('last')
        self.git('push')
        (self.repo/'MacPreview/Music.mm').write_text('dirty worktree')
        self.assertIn('published', self.cli('wait', two))
        self.assertIn('v0.13.2', self.cli('status', one))
        self.cli('retry', failed)
        self.assertIn('published', self.cli('wait', failed))
        self.assertEqual((self.state/'result').read_text().splitlines(),
                         ['v0.13.0 first','v0.13.2 delay','v0.13.3 last','v0.13.1 fail'])
        self.git('push')
        self.assertEqual(len(list((self.state/'jobs').glob('*.json'))), 5)
        # A missing worker must not veto a reference transaction or a push.
        worker = next((self.state/'bin').glob('*/mac_release.py'))
        worker.rename(worker.with_suffix('.disabled'))
        last = self.commit('ship without worker')
        self.git('push')
        self.assertIn(last, self.git('ls-remote','origin','refs/heads/main'))
        self.cli('uninstall')
        self.assertFalse((self.repo/'.git/hooks/pre-push').exists())
        foreign = self.repo/'.git/hooks/reference-transaction'
        foreign.write_text('#!/bin/sh\nexit 0\n')
        self.cli('install', fail=True)
        self.assertEqual(foreign.read_text(), '#!/bin/sh\nexit 0\n')

    def run_case(self, fmt):
        with tempfile.TemporaryDirectory(prefix='lune git ') as temp:
            self.repo = Path(temp).resolve()/'作業 copy'
            self.repo.mkdir()
            self.env = {k:v for k,v in os.environ.items() if not k.startswith('GIT_')}
            self.env.update(GIT_CONFIG_NOSYSTEM='1', GIT_CONFIG_GLOBAL='/dev/null',
                            GIT_AUTHOR_NAME='Test', GIT_AUTHOR_EMAIL='local@example.invalid',
                            GIT_COMMITTER_NAME='Test', GIT_COMMITTER_EMAIL='local@example.invalid')
            try:
                self.exercise(fmt)
            except Exception:
                for log in ('worker.log', 'hooks.log'):
                    if (self.state/log).exists():
                        print((self.state/log).read_text()[-1200:], file=sys.stderr)
                raise

    def test_git_sha256(self):
        self.run_case('sha256')

    def test_git_sha1(self):
        self.run_case('sha1')


if __name__ == '__main__':
    unittest.main(verbosity=2)
