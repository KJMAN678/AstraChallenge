"""Local opt-in Git hooks and a durable, single-writer macOS release queue."""
import argparse
import contextlib
import fcntl
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import time

import mac_build as build
import mac_publish as publish

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
HOOKS = ('pre-push', 'reference-transaction')
FILES = ('mac_build.py', 'mac_release.py', 'mac_publish.py')
MARKER = '# Lune Metal release hook v1'
TERMINAL = ('published', 'failed', 'skipped')
OID = re.compile(r'(?:[0-9a-f]{40}|[0-9a-f]{64})')


def git(root, *args):
    return build.run(['/usr/bin/git', *args], cwd=root).strip()


def state_dir(root):
    directory = git(root, 'rev-parse', '--path-format=absolute', '--git-common-dir')
    return Path(directory) / 'lune-release'


def remote_url(root):
    url = git(root, 'remote', 'get-url', '--push', '--all', 'origin')
    fetch = git(root, 'remote', 'get-url', '--all', 'origin')
    allowed = {prefix + publish.REPO + suffix
               for prefix in ('git@github.com:', 'ssh://git@github.com/', 'https://github.com/')
               for suffix in ('', '.git')}
    if url not in allowed or fetch not in allowed:
        raise RuntimeError('origin の取得・送信先を確認してください。対象は ' + publish.REPO + ' のみです。')
    mapping = git(root, 'config', '--get-all', 'remote.origin.fetch').splitlines()
    if not set(mapping).intersection({'+refs/heads/*:refs/remotes/origin/*',
                                     '+refs/heads/main:refs/remotes/origin/main'}):
        raise RuntimeError('origin/main の追跡設定が必要です。')
    return url


def save(path, data, mode=0o600):
    path.parent.mkdir(parents=True, exist_ok=True)
    fd, tmp = tempfile.mkstemp(dir=path.parent, prefix='.lune-')
    with os.fdopen(fd, 'wb') as out:
        os.fchmod(fd, mode)
        out.write(data if isinstance(data, bytes) else
                  (json.dumps(data, ensure_ascii=False, indent=2) + '\n').encode())
        out.flush()
        os.fsync(fd)
    os.replace(tmp, path)


def read(path):
    return json.loads(path.read_text())


@contextlib.contextmanager
def lock(path, wait=True):
    with path.open('a') as file:
        fcntl.flock(file, fcntl.LOCK_EX | (0 if wait else fcntl.LOCK_NB))
        yield


def snapshot():
    return hashlib.sha256(b''.join((HERE / f).read_bytes() for f in FILES)).hexdigest()[:24]


def wrapper(name, version):
    # Use a fixed private copy. A checkout, fetch or dirty worktree cannot
    # supply code for the Git hooks or change a running release worker.
    # Keep the same Git PID across callbacks even though /bin/sh stays alive
    # to return success on bootstrap failure. Never block ref transactions.
    return (f'#!/bin/sh\n{MARKER}\n'
            f'if [ "{name}" = reference-transaction ] && [ "$1" != committed ]; then exit 0; fi\n'
            f'LUNE_GIT_PID="$PPID" /usr/bin/python3 -E -s -B "$(dirname "$0")/../lune-release/bin/{version}/'
            f'mac_release.py" {name} "$@" || echo "Lune release hook unavailable" >&2\n'
            'exit 0\n').encode()


def configure(root, remove=False):
    state = state_dir(root)
    if state.parent != root.resolve() / '.git':
        raise RuntimeError('インストールは元のリポジトリで実行してください。')
    hooks = state.parent / 'hooks'
    actual = Path(git(root, 'rev-parse', '--path-format=absolute', '--git-path', 'hooks'))
    if actual != hooks or hooks.is_symlink() or state.is_symlink():
        raise RuntimeError('既存の hooksPath またはリンクがあるため変更しません。')
    for name in HOOKS:
        hook = hooks / name
        if hook.is_symlink() or (hook.exists() and MARKER.encode() not in hook.read_bytes().splitlines()[:2]):
            raise RuntimeError('既存のフックを保持しました ' + str(hook))
    if remove:
        for name in HOOKS:
            (hooks / name).unlink(missing_ok=True)
        print('このリポジトリのリリースフックを解除しました。履歴は残しています。')
        return
    url = remote_url(root)
    gh = shutil.which('gh')
    if not gh:
        raise RuntimeError('GitHub CLI (gh) が必要です。')
    version = snapshot()
    state.mkdir(mode=0o700, exist_ok=True)
    for f in FILES:
        save(state / 'bin' / version / f, (HERE / f).read_bytes())
    save(state / 'config.json', dict(root=str(root.resolve()), url=url, gh=gh, version=version))
    for name in HOOKS:
        save(hooks / name, wrapper(name, version), 0o700)
    print('自動公開を設定しました', state)


def process_key(pid):
    # Failed / dry-run pushes leave no reference update. Pair only the two
    # callbacks from this exact Git process. A later fetch can reuse its PID.
    p = subprocess.run(['/bin/ps', '-p', str(pid), '-o', 'lstart=,comm='],
                       stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, env={'LC_ALL': 'C'})
    if p.returncode or not p.stdout.strip():
        return None
    return str(pid) + '-' + hashlib.sha256(p.stdout).hexdigest()[:20]


def changed(root, before, sha):
    args = (['ls-tree', '-r', '-z', '--name-only', sha] if not before.strip('0') else
            ['diff', '--name-only', '--no-ext-diff', '--no-renames', '-z', before, sha, '--'])
    names = build.run(['/usr/bin/git', *args], cwd=root).split('\0')
    return any(build.is_input(name) for name in names if name)


class Queue:
    def __init__(self, state):
        self.state = state
        self.config = read(state / 'config.json')
        self.root = Path(self.config['root'])
        self.jobs = state / 'jobs'
        self.worker = state / 'worker.lock'

    def path(self, sha):
        if not OID.fullmatch(sha):
            raise ValueError('コミットIDが不正です。')
        return self.jobs / (sha + '.json')

    def entries(self):
        return sorted((read(f) for f in self.jobs.glob('*.json')), key=lambda j: j['order'])

    def update(self, job, **changes):
        job.update(changes, updated=int(time.time()))
        save(self.path(job['sha']), job)
        print(job['sha'][:12], job.get('version', '-'), job['status'], job['step'], flush=True)

    def enqueue(self, before, sha, parent, retry=False):
        with lock(self.state / 'enqueue.lock'):
            path = self.path(sha)
            if retry:
                if not path.exists():
                    raise RuntimeError('このMacから送信した記録がありません。')
                job = read(path)
                if job['status'] in ('skipped', 'published'):
                    raise RuntimeError('このコミットは公開済み、または対象外です。')
                if job['status'] == 'running':
                    try:
                        with lock(self.worker, wait=False):
                            pass
                    except BlockingIOError:
                        raise RuntimeError('すでに処理中です。')
                if job['status'] == 'queued':
                    self.launch()
                    return
            else:
                if path.exists():
                    return
                job = dict(sha=sha, before=before, attempts=0)
            self.update(job, status='queued', step='待機中', order=time.time_ns(),
                        parent=parent, error='')
            self.launch()

    def launch(self):
        # Do not keep the git transport or its stdout open, and never inherit
        # GIT_DIR, index overrides, credentials, or development SDK overrides.
        env = {k: os.environ[k] for k in ('HOME', 'USER', 'LOGNAME', 'TMPDIR', 'SSH_AUTH_SOCK',
                                          'LANG', 'LC_CTYPE', '__CF_USER_TEXT_ENCODING') if k in os.environ}
        env.update(PATH='/usr/bin:/bin:/usr/sbin:/sbin:/opt/homebrew/bin:/usr/local/bin',
                   GIT_TERMINAL_PROMPT='0', GH_PROMPT_DISABLED='1', GH_NO_UPDATE_NOTIFIER='1',
                   PYTHONUNBUFFERED='1')
        with (self.state / 'worker.log').open('ab') as log:
            subprocess.Popen(['/usr/bin/python3', '-E', '-s', '-B', '-u', self.state / 'bin' / self.config['version'] / 'mac_release.py', 'worker'],
                             stdin=subprocess.DEVNULL, stdout=log, stderr=subprocess.STDOUT,
                             cwd=self.root, env=env, close_fds=True, start_new_session=True)

    def drain(self):
        with lock(self.worker):
            while True:
                # Every successful push starts a worker. Waiting workers cover
                # the race between the last queue check and releasing this lock.
                with lock(self.state / 'enqueue.lock'):
                    jobs = self.entries()
                    job = next((j for j in jobs if j['status'] in ('running', 'queued')), None)
                    if not job:
                        return
                    self.update(job, status='running', step='push 完了待ち', attempts=job['attempts'] + 1)
                try:
                    parent = job.get('parent')
                    if parent:
                        pid = int(parent.split('-')[0])
                        while process_key(pid) == parent:
                            time.sleep(.2)
                    if remote_url(self.root) != self.config['url']:
                        raise RuntimeError('設定時と origin が異なります。')
                    if not changed(self.root, job['before'], job['sha']):
                        self.update(job, status='skipped', step='ゲームの変更なし')
                        continue
                    publish.Release(self, job).execute()
                except Exception as exc:
                    error = publish.safe_error(exc)
                    print(error, flush=True)
                    self.update(job, status='failed', error=error)

    def status(self, rev=None, wait=False):
        sha = git(self.root, 'rev-parse', '--verify', '--end-of-options', rev+'^{commit}') if rev else None
        if not sha:
            jobs = self.entries()[-12:]
            if not jobs:
                print('送信履歴はまだありません。')
            for job in jobs:
                display(job)
            return 0
        path = self.path(sha)
        if not path.exists():
            raise RuntimeError('対象の送信履歴がありません。フックと origin/main を確認してください。')
        last = None
        while True:
            job = read(path)
            if last != (job['step'], job['status']):
                display(job)
                last = job['step'], job['status']
            if not wait or job['status'] in TERMINAL:
                return int(job['status'] == 'failed')
            if time.time() - job['updated'] > 15:
                try:
                    with lock(self.worker, wait=False):
                        raise RuntimeError('ワーカーが停止しています。retry で同じ版を再開できます。')
                except BlockingIOError:
                    pass
            time.sleep(2)


def display(job):
    print(job['sha'], job.get('version', '-'), job['status'], job['step'], flush=True)
    if job.get('error'):
        print(job['error'], '\n./Tools/release-mac.sh retry', job['sha'])
    if job.get('url'):
        print(job['url'])

def hook(state, name, args):
    parent = int(os.environ.get('LUNE_GIT_PID', os.getppid()))
    if name == 'pre-push':
        if len(args) != 2 or args[0] != 'origin' or args[1] != read(state / 'config.json')['url']:
            return
        for line in sys.stdin:
            local, sha, remote, old = line.split()
            if local == 'HEAD' and remote == 'refs/heads/main':
                local = git(Path.cwd(), 'symbolic-ref', '--quiet', 'HEAD')
            if (local != 'refs/heads/main' or remote != 'refs/heads/main' or
                    not OID.fullmatch(sha) or not OID.fullmatch(old) or not sha.strip('0') or sha == old):
                continue
            key = process_key(parent)
            if not key:
                raise RuntimeError('送信プロセスを確認できません。')
            intents = state / 'intents'
            for stale in intents.glob('*.json'):
                if time.time() - stale.stat().st_mtime > 86400:
                    stale.unlink(missing_ok=True)
            save(intents / (key + '.json'), dict(before=old, sha=sha))
    elif args == ['committed']:
        for line in sys.stdin:
            _, sha, ref = line.split()
            if ref != 'refs/remotes/origin/main' or not sha.strip('0'):
                continue
            key = process_key(parent)
            if not key:
                return
            intent = state / 'intents' / (key + '.json')
            if intent.exists():
                item = read(intent)
                if item['sha'] == sha:
                    Queue(state).enqueue(item['before'], sha, key)
                    intent.unlink(missing_ok=True)


def main(argv):
    os.umask(0o077)
    if argv and argv[0] in HOOKS:
        if argv[0] == 'reference-transaction' and argv[1:] != ['committed']:
            return 0
        # The hook is advisory. No validation, signing or publishing failure
        # may reject a push, or break unrelated Git operations.
        state = HERE.parents[1]
        try:
            with (state / 'hooks.log').open('a') as log, contextlib.redirect_stdout(log):
                hook(state, argv[0], argv[1:])
        except Exception as exc:
            print('Lune フックの記録に失敗しました', publish.safe_error(exc), file=sys.stderr)
        return 0
    if argv == ['worker']:
        if HERE.parent.name != 'bin' or HERE.parents[1].name != 'lune-release':
            raise RuntimeError('ワーカーはリポジトリ専用のフックから起動してください。')
        Queue(HERE.parents[1]).drain()
        return 0
    parser = argparse.ArgumentParser()
    commands = parser.add_subparsers(dest='action', required=True)
    for cmd in ('install', 'uninstall', 'doctor', 'sign-check'):
        commands.add_parser(cmd)
    commands.add_parser('status').add_argument('commit', nargs='?')
    commands.add_parser('retry').add_argument('commit')
    commands.add_parser('wait').add_argument('commit', nargs='?', default='HEAD')
    args = parser.parse_args(argv)
    if args.action in ('install', 'uninstall'):
        configure(ROOT, remove=args.action == 'uninstall')
        return 0
    if args.action == 'sign-check':
        publish.sign_check(ROOT)
        return 0
    state = state_dir(ROOT)
    if args.action == 'doctor':
        url = remote_url(ROOT)
        publish.doctor(ROOT, shutil.which('gh'))
        config = state / 'config.json'
        hooks = Path(git(ROOT, 'rev-parse', '--path-format=absolute', '--git-path', 'hooks'))
        if (hooks != state.parent / 'hooks' or not config.exists() or read(config).get('url') != url or
                read(config).get('root') != str(ROOT) or read(config).get('gh') != shutil.which('gh') or
                read(config).get('version') != snapshot() or
                not all((state / 'bin' / snapshot() / f).is_file() and
                        (state / 'bin' / snapshot() / f).read_bytes() == (HERE / f).read_bytes() for f in FILES)):
            raise RuntimeError('リリース設定を更新してください。./Tools/release-mac.sh install')
        for name in HOOKS:
            f = state.parent / 'hooks' / name
            if not os.access(f, os.X_OK) or f.read_bytes() != wrapper(name, snapshot()):
                raise RuntimeError('フックを設定してください。./Tools/release-mac.sh install')
        print('Git hooks OK   origin/main')
        return 0
    queue = Queue(state)
    if args.action == 'retry':
        sha = git(ROOT, 'rev-parse', '--verify', '--end-of-options', args.commit+'^{commit}')
        queue.enqueue('', sha, None, retry=True)
        return 0
    return queue.status(args.commit, args.action == 'wait')


if __name__ == '__main__':
    try:
        sys.exit(main(sys.argv[1:]))
    except (OSError, ValueError, RuntimeError, subprocess.SubprocessError) as error:
        sys.exit(publish.safe_error(error))
