"""Release exactly the locally pushed tree. Public releases are immutable here."""
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import time
import uuid
import zipfile

import mac_build as build

REPO = 'KJMAN678/AstraChallenge'
BASE = 'https://github.com/' + REPO + '/releases'
PROFILE = 'LuneNotary'
TAG = re.compile(r'v0\.13\.(0|[1-9][0-9]*)')
GIT = '/usr/bin/git'
XCRUN = '/usr/bin/xcrun'


def safe_error(error):
    text = str(error).replace(str(Path.home()), '~')
    text = re.sub(r'(Developer ID Application:|TeamIdentifier=|Authorization:|https?://\S+\?)[^\n]*',
                  '[private]', text, flags=re.I)
    text = re.sub(r'\S+@\S+|github_pat_\w+|gh[pousr]_\w+|\b[A-F0-9]{40}\b', '[private]', text)
    return text[-1500:]


def sha256(path):
    h = hashlib.sha256()
    with path.open('rb') as f:
        for block in iter(lambda: f.read(1024 * 1024), b''):
            h.update(block)
    return h.hexdigest()


def apple(*args, timeout=180):
    out = build.run([XCRUN, 'notarytool', *args, '--keychain-profile', PROFILE,
                     '--output-format', 'json'], timeout=timeout)
    return json.loads(out)


def doctor(root, gh):
    if not gh:
        raise RuntimeError('GitHub CLI (gh) をインストールしてください。')
    build.developer_identity()
    print('Developer ID Application OK')
    if not isinstance(apple('history').get('history'), list):
        raise RuntimeError('公証用プロファイルを確認できませんでした。')
    print('Apple Notary Service OK   ' + PROFILE)
    repo = json.loads(build.run([gh, 'api', '--hostname', 'github.com', 'repos/' + REPO], cwd=root))
    if (repo['full_name'] != REPO or repo['private'] or repo['default_branch'] != 'main' or
            not repo['permissions']['push']):
        raise RuntimeError('公開先、既定のブランチまたはGitHubの権限が異なります。')
    print('GitHub OK   ' + REPO)


def sign_check(root):
    local = root / 'Builds/Lune.app'
    build.verify(local)
    if build.info(local).get('LuneSourceDigest') != build.fingerprint(root):
        raise RuntimeError('先に ./Tools/build-mac.sh で現在のゲームを検証してください。')
    folder = Path(tempfile.mkdtemp(prefix='Metal-sign.', dir=root / 'Artifacts'))
    app = folder / 'Lune.app'
    print('署名の確認用コピー', app, flush=True)
    build.run(['/usr/bin/ditto', local, app])
    build.sign(app, root, build.developer_identity())
    build.distribution_check(app, ticket=False)
    package(app, folder / build.ZIP)
    extracted = unpack(folder / build.ZIP, folder)
    build.distribution_check(extracted, ticket=False)
    build.smoke(extracted, folder / 'check')
    print('Developer ID・Hardened Runtime・JIT・タイムスタンプ・ZIP展開テスト OK。公証・公開は行っていません。')


def export(root, sha, source):
    # No checkout, staging area or worktree registration. Reject links and
    # special files before extracting anything, also on Command Line Tools' Python.
    source.mkdir()
    entries = build.run([GIT, 'ls-tree', '-r', '-z', sha], cwd=root)
    for record in entries.rstrip('\0').split('\0'):
        head, name = record.split('\t', 1)
        if head.split()[0] not in ('100644', '100755') or '..' in Path(name).parts or Path(name).is_absolute():
            raise RuntimeError('配布ソース内のリンクまたは特殊ファイル ' + name)
    archive = source.parent / 'source.tar'
    build.run([GIT, 'archive', '--format=tar', '-o', archive, sha], cwd=root)
    build.run(['/usr/bin/tar', '-xf', archive, '-C', source], cwd=root)
    archive.unlink()


def choose_version(sha, job, jobs, tags, releases):
    # Reservations survive signing, notary and upload failures. Retrying an
    # older reservation never changes which newer release is marked latest.
    existing = [tag for tag, ref in tags.items() if ref == sha and TAG.fullmatch(tag)]
    versions = {j['version'] for j in jobs if j.get('version')} | set(tags) | set(releases)
    highest = max((int(t[6:]) for t in versions if TAG.fullmatch(t)), default=-1)
    tag = job.get('version') or (existing[0] if existing else 'v0.13.' + str(highest + 1))
    if (not TAG.fullmatch(tag) or tags.get(tag, sha) != sha or
            any(t != tag for t in existing) or
            any(j['sha'] != sha and j.get('version') == tag for j in jobs)):
        raise RuntimeError('版番号またはコミットが既存の予約と競合しています。')
    return tag


def package(app, dest):
    build.run(['/usr/bin/ditto', '-c', '-k', '--sequesterRsrc', '--keepParent', app, dest])
    build.run(['/usr/bin/unzip', '-tq', dest])


def unpack(archive, parent):
    with zipfile.ZipFile(archive) as z:
        if not z.namelist() or any(not n.startswith(('Lune.app/', '__MACOSX/')) or
                                   '..' in Path(n).parts for n in z.namelist()):
            raise RuntimeError('配布ZIPの構成が不正です。')
    directory = Path(tempfile.mkdtemp(dir=parent, prefix='展開 テスト-'))
    build.run(['/usr/bin/ditto', '-x', '-k', archive, directory])
    return directory / 'Lune.app'


class Release:
    def __init__(self, queue, job):
        self.queue = queue
        self.job = job
        self.root = queue.root
        self.gh = queue.config['gh']
        self.sha = job['sha']
        self.marker = '<!-- Lune ' + self.sha + ' -->'
        self.work = self.root / 'Artifacts' / 'Metal-releases' / self.sha
        self.work.mkdir(parents=True, exist_ok=True)

    def step(self, step, **kwargs):
        self.queue.update(self.job, step=step, **kwargs)

    def api(self, path, *args):
        body = build.run([self.gh, 'api', '--hostname', 'github.com',
                          f'repos/{REPO}/{path}', *args], cwd=self.root)
        return json.loads(body) if body.strip() else None

    def pages(self, path):
        return [item for page in self.api(path, '--paginate', '--slurp') for item in page]

    def confirm_main(self):
        # A newer local push can reach GitHub while this job waits. Require
        # either the exact pushed tip, or a verified descendant on main.
        for n in range(4):
            tip = self.api('git/ref/heads/main')['object']['sha']
            if tip == self.sha:
                return
            if re.fullmatch(r'[0-9a-f]{40}|[0-9a-f]{64}', tip):
                check = subprocess.run([GIT, 'merge-base', '--is-ancestor', self.sha, tip],
                                       cwd=self.root, stderr=subprocess.DEVNULL)
                if check.returncode == 0:
                    return
            if n != 3:
                time.sleep(2 ** n)
        raise RuntimeError('GitHub main からこのコミットを確認できません。')

    def inventory(self):
        tags = {}
        for ref in self.pages('git/matching-refs/tags/v0.13.'):
            tag = ref['ref'].removeprefix('refs/tags/')
            if TAG.fullmatch(tag):
                target = ref['object']
                if target['type'] == 'tag':
                    target = self.api('git/tags/' + target['sha'])['object']
                tags[tag] = target['sha']
        releases = {r['tag_name']: r for r in self.pages('releases?per_page=100')}
        return tags, releases

    def build_signed(self):
        attempt = Path(tempfile.mkdtemp(prefix='build-', dir=self.work))
        self.step('対象コミットの展開', attempt=attempt.name, submission='', accepted=False, digest='')
        # MSBuild walks parent directories for .git and Directory.Build.* even
        # when Git itself honours GIT_CEILING_DIRECTORIES. Build outside the repo.
        with tempfile.TemporaryDirectory(prefix='Lune-source-') as directory:
            source = Path(directory) / 'Source'
            export(self.root, self.sha, source)
            self.step('共通テスト・Metalビルド・Developer ID署名・起動検証')
            env = dict(os.environ, GIT_CEILING_DIRECTORIES=directory,
                       LUNE_TOOLCHAIN=str(self.root / '.toolchain'))
            output = build.run([source / 'Tools/build-mac.sh', '--release-stage', attempt / 'Signed',
                                '--commit', self.sha, '--version', self.tag[1:]],
                               cwd=source, env=env, timeout=2400, show=True)
            (attempt / 'build.log').write_text(output)
        self.validate(attempt / 'Signed/Lune.app', False)
        return attempt

    def validate(self, app, ticket=True):
        build.distribution_check(app, ticket=ticket)
        cfg = build.info(app)
        if cfg.get('LuneCommit') != self.sha or cfg['CFBundleShortVersionString'] != self.tag[1:]:
            raise RuntimeError('配布アプリのコミットまたはバージョンが一致しません。')

    def notarize(self, attempt):
        app = attempt / 'Signed/Lune.app'
        submission = self.job.get('submission')
        if not submission:
            self.step('Apple公証申請')
            bundle = attempt / 'notary.zip'
            package(app, bundle)
            result = apple('submit', bundle, '--no-progress', '--no-wait', timeout=1800)
            submission = str(uuid.UUID(result['id']))
            self.step('Apple公証の審査待ち', submission=submission)
        if not self.job.get('accepted'):
            while True:
                status = apple('info', submission)['status']
                if status == 'Accepted':
                    self.step('公証承認済み', accepted=True)
                    break
                if status != 'In Progress':
                    self.step('公証未承認', submission='', rejected=submission)
                    log = attempt / 'notary.json'
                    build.run([XCRUN, 'notarytool', 'log', submission, log,
                               '--keychain-profile', PROFILE])
                    raise RuntimeError('Apple公証 ' + status + '   ' + str(log))
                time.sleep(30)
        self.step('公証チケット添付・Gatekeeper検証')
        for delay in (0, 5, 15, 45):
            if delay:
                time.sleep(delay)
            try:
                build.run([XCRUN, 'stapler', 'staple', app])
                self.validate(app)
                break
            except RuntimeError:
                if delay == 45:
                    raise
        self.step('ZIP展開・動作検証')
        archive = attempt / build.ZIP
        package(app, archive)
        self.check_archive(archive)
        self.step('署名・公証・動作を確認済み', digest=sha256(archive))
        return archive

    def check_archive(self, archive):
        app = unpack(archive, archive.parent)
        self.validate(app)
        build.smoke(app, app.parent / 'check')
        shutil.rmtree(app.parent)

    def prepare(self):
        attempt = self.work / self.job.get('attempt', '')
        if self.job.get('submission') and (attempt / 'Signed/Lune.app').is_dir():
            self.validate(attempt / 'Signed/Lune.app', False)
            archive = attempt / build.ZIP
            if self.job.get('digest') and archive.is_file() and sha256(archive) == self.job['digest']:
                self.check_archive(archive)
                return archive
        else:
            attempt = self.build_signed()
        return self.notarize(attempt)

    def verify_release(self, release, tags):
        if tags.get(self.tag) != self.sha or self.marker not in (release.get('body') or ''):
            raise RuntimeError('既存リリースの対象が異なります。変更せずに停止しました。')

    def download_draft(self, asset, dest):
        with dest.open('wb') as f:
            subprocess.run([self.gh, 'api', '--hostname', 'github.com',
                            f"repos/{REPO}/releases/assets/{asset['id']}",
                            '-H', 'Accept: application/octet-stream'], cwd=self.root,
                           stdout=f, check=True, timeout=1200)

    def upload(self, archive):
        self.step('GitHubのタグ・下書きの確認')
        self.confirm_main()
        tags, releases = self.inventory()
        release = releases.get(self.tag)
        if release:
            self.verify_release(release, tags)
            if not release['draft']:
                return
        else:
            if self.tag in tags and tags[self.tag] != self.sha:
                raise RuntimeError('既存タグは変更しません。')
            if self.tag not in tags:
                ref = self.api('git/refs', '-X', 'POST', '-f', 'ref=refs/tags/' + self.tag,
                               '-f', 'sha=' + self.sha)
                if ref['object']['sha'] != self.sha:
                    raise RuntimeError('タグの対象が異なります。')
            notes = ('Apple Silicon 搭載の Mac、macOS 14 以上に対応。'
                     '下の **Lune-AppleSilicon.zip** を展開し、Lune.app を開いてください。'
                     'Unity と .NET の追加インストールは不要です。\n\n'
                     '全17話、両城と町の屋根切り替え、世界の異変、BGM 4曲を収録。'
                     'Unity 版のセーブはそのまま残ります。\n\n'
                     'SHA-256  ' + chr(96) + self.job['digest'] + chr(96) + '\n\n' + self.marker)
            release = self.api('releases', '-X', 'POST', '-F', 'draft=true',
                               '-f', 'tag_name=' + self.tag, '-f', 'target_commitish=' + self.sha,
                               '-f', 'name=鐘の町リュネ Metal版 ' + self.tag, '-f', 'body=' + notes)
        if not release['draft']:
            raise RuntimeError('下書きの作成に失敗しました。')
        path = 'releases/' + str(release['id'])
        self.step('下書きにZIPをアップロード')
        asset = next((a for a in release['assets'] if a['name'] == build.ZIP), None)
        if asset and asset.get('state') == 'starter' and asset['size'] == 0:
            # GitHub may leave an empty placeholder after a 502. Only remove
            # this particular incomplete upload while the release is a draft.
            current = self.api(path)
            if not current['draft'] or self.marker not in current['body']:
                raise RuntimeError('下書きが外部で変更されました。')
            self.api('releases/assets/' + str(asset['id']), '-X', 'DELETE')
            asset = None
        if not asset:
            build.run([self.gh, 'release', 'upload', self.tag, archive, '--repo', REPO],
                      cwd=self.root, timeout=1800)
        current = self.api(path)
        assets = current['assets']
        if (not current['draft'] or len(assets) != 1 or assets[0]['name'] != build.ZIP or
                assets[0]['state'] != 'uploaded' or assets[0]['size'] != archive.stat().st_size or
                self.job['digest'] not in current['body']):
            raise RuntimeError('下書きのファイルが不完全です。公開を保留しました。')
        self.step('下書きから再取得・ZIP照合')
        with tempfile.TemporaryDirectory(dir=self.work) as d:
            test = Path(d) / build.ZIP
            self.download_draft(assets[0], test)
            if sha256(test) != self.job['digest']:
                raise RuntimeError('GitHubの下書きと署名済みZIPが一致しません。')
        self.confirm_main()
        tags, releases = self.inventory()
        current = self.api(path)
        self.verify_release(current, tags)
        if not current['draft'] or [a['id'] for a in current['assets']] != [assets[0]['id']]:
            raise RuntimeError('下書きが外部で変更されました。')
        newer = any(TAG.fullmatch(t) and int(t[6:]) > int(self.tag[6:]) and not r['draft']
                    for t, r in releases.items())
        self.step('GitHub Releasesで公開')
        result = self.api(path, '-X', 'PATCH', '-F', 'draft=false',
                          '-f', 'make_latest=' + ('false' if newer else 'true'))
        if result['draft']:
            raise RuntimeError('下書きの公開を確認できませんでした。')

    def verify_public(self):
        self.step('公開URLから匿名で再取得・Gatekeeper・起動検証')
        release = self.api('releases/tags/' + self.tag)
        self.verify_release(release, self.inventory()[0])
        asset = next((a for a in release['assets'] if a['name'] == build.ZIP), None)
        if release['draft'] or not asset or asset['state'] != 'uploaded':
            raise RuntimeError('公開済みのZIPを確認できません。')
        digest = self.job.get('digest') or (asset.get('digest') or '').removeprefix('sha256:')
        if not digest or digest not in release['body']:
            raise RuntimeError('公開ZIPの照合用ハッシュがありません。')
        url = BASE + '/download/' + self.tag + '/' + build.ZIP
        with tempfile.TemporaryDirectory(dir=self.work) as directory:
            dest = Path(directory) / build.ZIP
            build.run(['/usr/bin/curl', '-q', '--fail', '--silent', '--show-error', '--location',
                       '--proto', '=https', '--proto-redir', '=https', '--retry', '3',
                       '--retry-all-errors', '-o', dest, url], cwd=self.root, timeout=1200)
            if sha256(dest) != digest:
                raise RuntimeError('公開したZIPが検証済みのファイルと異なります。')
            self.check_archive(dest)
            # Retain the verified version locally. An old retry must not replace
            # either the newest published zip or a running development build.
            out = self.root / 'Builds/Releases' / self.tag
            out.mkdir(parents=True, exist_ok=True)
            os.replace(dest, out / build.ZIP)
        self.queue.update(self.job, status='published', step='公開・ダウンロード検証完了',
                          digest=digest, url=url, error='')

    def execute(self):
        self.step('GitHub main の照合')
        self.confirm_main()
        tags, releases = self.inventory()
        self.tag = choose_version(self.sha, self.job, self.queue.entries(), tags, releases)
        self.step('版番号を確保', version=self.tag)
        release = releases.get(self.tag)
        if release:
            self.verify_release(release, tags)
        if not release or release['draft']:
            archive = self.prepare()
            self.upload(archive)
        # A lost HTTP response after publication can be retried read-only.
        self.verify_public()
