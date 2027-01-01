"""Build, verify and transactionally install the standalone Lune Metal player."""
import argparse
import fcntl
import hashlib
import json
import os
from pathlib import Path
import plistlib
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parents[1]
DEFAULT_VERSION = '0.13.0'
BUNDLE = 'local.astrachallenge.lune.metal'
UNITY = 'local.astrachallenge.lune'
ZIP = 'Lune-AppleSilicon.zip'
# Use the same definition for the development cache and old..new push comparison.
SOURCES = ('Lune/Assets/Scripts/Art/', 'Lune/Assets/Scripts/Play/', 'Lune/Assets/Scripts/World/')
INPUTS = ('Tools/Emblem.mm', 'Tools/icon.sh', 'Tools/preview.sh', 'Tools/build-mac.sh',
          'Tools/mac_build.py', 'Tools/mac_release.py', 'Tools/mac_publish.py', 'Tools/release-mac.sh',
          'Tools/test.sh', 'global.json', 'Directory.Build.props', 'Directory.Build.targets', 'NuGet.Config')


def is_input(name):
    if name.startswith(SOURCES):
        return name.endswith('.cs')
    if name.startswith('Lune/Assets/Resources/Music/'):
        return name.endswith('.ogg')
    if name.startswith('MacPreview/'):
        return not {'bin', 'obj'}.intersection(Path(name).parts) and name.endswith(
            ('.cs', '.csproj', '.props', '.targets', '.metal', '.mm', '.h', '.plist',
             '.entitlements', 'packages.lock.json'))
    return name in INPUTS


def fingerprint(root):
    files = [root / p for p in INPUTS if (root / p).is_file()]
    for part in (*SOURCES, 'Lune/Assets/Resources/Music', 'MacPreview'):
        for path in (root / part).rglob('*'):
            if path.is_file() and is_input(path.relative_to(root).as_posix()):
                files.append(path)
    digest = hashlib.sha256()
    for path in sorted(files):
        digest.update(path.relative_to(root).as_posix().encode() + b'\x00')
        digest.update(hashlib.sha256(path.read_bytes()).digest())
    return digest.hexdigest()


def run(args, *, cwd=ROOT, env=None, timeout=300, show=False):
    result = subprocess.run([str(x) for x in args], cwd=cwd, env=env,
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=timeout)
    out = result.stdout.decode(errors='replace')
    if show and out:
        print(out.rstrip(), flush=True)
    if result.returncode:
        raise RuntimeError(f'{Path(args[0]).name} ({result.returncode})\n{out[-3000:]}')
    return out


def info(app):
    return plistlib.loads((app / 'Contents/Info.plist').read_bytes())


def verify(app):
    run(['/usr/bin/codesign', '--verify', '--deep', '--strict', app])
    binaries = [app / 'Contents/MacOS/Lune', *sorted((app / 'Contents/Frameworks').glob('*.dylib'))]
    run(['/usr/bin/lipo', '-verify_arch', 'arm64', binaries[0]])
    headers = run(['/usr/bin/otool', '-arch', 'arm64', '-l', *binaries])
    minimums = re.findall(r'^\s*minos\s+([0-9]+)\.([0-9]+)', headers, re.M)
    if len(minimums) != len(binaries) or any((int(major), int(minor)) > (14, 0) for major, minor in minimums):
        raise RuntimeError('同梱バイナリに macOS 14.0 / arm64 非対応のものがあります。')
    data = info(app)
    if data['CFBundleIdentifier'] != BUNDLE or data['LSMinimumSystemVersion'] != '14.0':
        raise RuntimeError('Metal版のアプリ識別子または最小OSが異なります。')
    for path in app.rglob('*'):
        if path.is_symlink() and (not path.exists() or app.resolve() not in path.resolve().parents):
            raise RuntimeError(f'アプリ外または無効なリンク {path.name}')


def developer_identity():
    identities = run(['/usr/bin/security', 'find-identity', '-v', '-p', 'codesigning'])
    found = set(re.findall(r'\b([A-F0-9]{40}) "Developer ID Application:', identities))
    if len(found) != 1:
        raise RuntimeError('キーチェーンの有効な Developer ID Application 署名IDを1件にしてください。')
    return found.pop()


def distribution_team(signature):
    # An ad hoc signature has no Team ID. Hardened Runtime library validation
    # requires the same team on the apphost and every bundled .NET library.
    team = re.search(r'^TeamIdentifier=([A-Za-z0-9]{10})$', signature, re.M)
    runtime = re.search(r'^CodeDirectory .*flags=0x[0-9a-fA-F]+\(([^)]*)\)', signature, re.M)
    if (not team or not runtime or 'runtime' not in runtime.group(1).split(',') or
            'Authority=Developer ID Application:' not in signature or 'Timestamp=' not in signature):
        raise RuntimeError('配布用署名、チーム、Hardened Runtime、タイムスタンプのいずれかがありません。')
    return team.group(1)


def distribution_check(app, *, ticket):
    verify(app)
    teams = {distribution_team(run(['/usr/bin/codesign', '-dvvv', code]))
             for code in [app, *(app / 'Contents/Frameworks').glob('*.dylib')]}
    if len(teams) != 1:
        raise RuntimeError('アプリと同梱ライブラリの署名チームが異なります。')
    result = subprocess.run(['/usr/bin/codesign', '-d', '--xml', '--entitlements', '-', app],
                            stdout=subprocess.PIPE, stderr=subprocess.PIPE, check=True)
    if plistlib.loads(result.stdout) != {'com.apple.security.cs.allow-jit': True}:
        raise RuntimeError('配布アプリの JIT 権限が正しくありません。')
    if ticket:
        run(['/usr/bin/xcrun', 'stapler', 'validate', app])
        run(['/usr/sbin/spctl', '--assess', '--type', 'execute', '--verbose=2', app])


def sign(app, source, identity='-'):
    """Sign each nested Mach-O before the outer bundle. Never sign recursively."""
    base = ['/usr/bin/codesign', '--force', '--sign', identity]
    if identity == '-':
        base += ['--timestamp=none']
    else:
        base += ['--timestamp', '--options', 'runtime']
    previous_mask = os.umask(0o022)
    try:
        for binary in sorted((app / 'Contents/Frameworks').glob('*.dylib')):
            run([*base, binary])
        run([*base, '--entitlements', source / 'MacPreview/Lune.entitlements', app])
    finally:
        os.umask(previous_mask)
    verify(app)


def assemble(root, stage, version, digest, commit='', identity='-', preview=False):
    if not re.fullmatch(r'0\.13\.(0|[1-9][0-9]*)', version):
        raise ValueError('バージョンは 0.13.x を指定してください。')
    raw = stage / 'publish'
    tools = Path(os.environ.get('LUNE_TOOLCHAIN', ROOT / '.toolchain')).resolve()
    env = dict(os.environ, LUNE_TOOLCHAIN=str(tools), LUNE_PREVIEW_OUT=str(raw),
               LUNE_VERSION=version, NUGET_PACKAGES=str(tools / '.nuget/packages'),
               EnableSourceLink='false', EnableSourceControlManagerQueries='false')
    print(f'Metal {version}   {stage}', flush=True)
    tests = run([root / 'Tools/test.sh'], cwd=root, env=env, timeout=900)
    line = next((s for s in tests.splitlines() if s.startswith('PASS ')), None)
    (stage / 'tests.log').write_text(tests)
    if not line:
        raise RuntimeError('共通テストの完了を確認できませんでした。')
    print(line, flush=True)
    run([root / 'Tools/preview.sh', '--build'], cwd=root, env=env, timeout=900, show=True)
    run([root / 'Tools/icon.sh', stage], cwd=root, env=env)
    app = stage / ('LunePreview.app' if preview else 'Lune.app')
    contents = app / 'Contents'
    bin_dir, resources, frameworks = (contents / name for name in ('MacOS', 'Resources', 'Frameworks'))
    for directory in (bin_dir, resources, frameworks):
        directory.mkdir(parents=True)
    cfg = plistlib.loads((root / 'MacPreview/Info.plist').read_bytes())
    cfg.update(CFBundleShortVersionString=version, CFBundleVersion=str(13000 + int(version.split('.')[-1])),
               LuneSourceDigest=digest, LuneCommit=commit)
    (contents / 'Info.plist').write_bytes(plistlib.dumps(cfg))
    shutil.copyfile(stage / 'Lune.icns', resources / 'Lune.icns')
    # The apphost resolves the real path of Lune.dll. Put the runtime beside
    # that assembly via relative links, with signed code in Frameworks.
    for file in raw.iterdir():
        if file.name == 'Lune':
            file.rename(bin_dir / 'Lune')
        elif file.name in ('Music', 'Lune.metal'):
            file.rename(resources / file.name)
        elif file.suffix in ('.dll', '.json', '.dylib'):
            directory = frameworks if file.suffix == '.dylib' else resources
            file.rename(directory / file.name)
            if directory == frameworks:
                (resources / file.name).symlink_to('../Frameworks/' + file.name)
            elif file.name == 'Lune.dll':
                (bin_dir / file.name).symlink_to('../Resources/Lune.dll')
        elif file.name != 'createdump' and file.suffix != '.pdb':
            raise RuntimeError('未確認の配布ファイル ' + file.name)
    if set(p.name for p in (resources / 'Music').iterdir()) != {'Day.ogg','Night.ogg','Road.ogg','Battle.ogg'}:
        raise RuntimeError('BGMの4曲を確認できませんでした。')
    # Include the license files corresponding to the restored NuGet versions.
    deps = json.loads((resources / 'Lune.deps.json').read_text())['libraries']
    packages = Path(env['NUGET_PACKAGES'])
    def package(name):
        key = next(k for k in deps if k.split('/')[0].lower() == name)
        return packages / key.lower().removeprefix('runtimepack.')
    notices = resources / 'Licenses'
    notices.mkdir()
    shutil.copyfile(package('nvorbis') / 'LICENSE', notices / 'NVorbis.txt')
    runtime = package('runtimepack.microsoft.netcore.app.runtime.osx-arm64')
    for name in ('LICENSE.TXT', 'THIRD-PARTY-NOTICES.TXT'):
        shutil.copyfile(runtime / name, notices / ('dotnet-' + name))
    if fingerprint(root) != digest:
        raise RuntimeError('ビルド中に入力が変わりました。再実行してください。')
    # The background queue keeps its private logs at 0600. The distributed
    # bundle itself should remain runnable by other users of a shared Mac.
    for path in [app, *app.rglob('*')]:
        if not path.is_symlink():
            path.chmod(0o755 if path.is_dir() or path.parent in (bin_dir, frameworks) else 0o644)
    sign(app, root, identity)
    return app


def smoke(app, log_dir, full=True):
    """No DLL search path, editor, SDK, global .NET or player's save directory."""
    app = app.resolve()
    verify(app)
    log_dir.mkdir(parents=True, exist_ok=True)
    binary = app / 'Contents/MacOS/Lune'
    sandbox = log_dir / 'no-sdk'
    sandbox.mkdir(exist_ok=True)
    env = {k: v for k, v in os.environ.items()
           if not k.startswith(('DYLD_', 'COREHOST_', 'DOTNET_', 'COMPlus_', 'NUGET_'))}
    env.update(PATH='/usr/bin:/bin:/usr/sbin:/sbin', DOTNET_ROOT=str(sandbox),
               DOTNET_ROOT_ARM64=str(sandbox), DOTNET_MULTILEVEL_LOOKUP='0')
    mode = 'all' if full else 'runtime'
    report = run([binary, '--check', mode], cwd=sandbox, env=env, timeout=140, show=True)
    (log_dir / 'runtime.log').write_text(report)
    if 'LUNE_METAL PASS ' + mode not in report:
        raise RuntimeError('起動テストが完了しませんでした。')
    picture = log_dir / 'Town.png'
    result = run([binary, '--out', picture, '--width', '1280', '--height', '800',
                  '--scene', 'Kingdom', '--camera', 'wide', '--time', '30',
                  '--ui', 'rooms-panel', '--saves', 'off'], cwd=sandbox, env=env, timeout=45)
    if 'Rendered ' not in result or picture.stat().st_size < 40000:
        raise RuntimeError('Metalの描画を確認できませんでした。')
    print(result.strip(), flush=True)
    # Exercise LaunchServices as well as the direct executable. The probe
    # closes only its own background window, never a running game.
    stdout, stderr = log_dir / 'window.log', log_dir / 'window.err'
    run(['/usr/bin/open','-n','-g','-W','--stdout',stdout,'--stderr',stderr,app,
         '--args','--probe','12','--scene','Kingdom','--saves','off'], cwd=sandbox, env=env, timeout=50)
    report = stdout.read_text() if stdout.exists() else ''
    if 'Mac window' not in report or ', OK' not in report or 'GPU ERROR' in report:
        raise RuntimeError('ウィンドウの描画を確認できませんでした。' +
                           (stderr.read_text()[-800:] if stderr.exists() else ''))
    print(report.strip(), flush=True)


def active(app):
    binary = str(app.resolve() / 'Contents/MacOS/Lune')
    # Include executable paths with spaces. A failure to inspect running apps
    # is not permission to overwrite one.
    commands = run(['/bin/ps','-axww','-o','command='])
    return any(s == binary or s.startswith(binary+' ') for s in commands.splitlines())


def relocate_unity(builds):
    """Free the standard output path without replacing a previous Unity backup."""
    old = builds / 'Lune.app'
    if not old.exists() or info(old)['CFBundleIdentifier'] != UNITY:
        return
    if (old / 'Contents/Frameworks/UnityPlayer.dylib').is_file() is False:
        raise RuntimeError('既存アプリの形式が不明なため変更しません。')
    target = builds / 'Unity'
    if (target / 'Lune.app').exists():
        target = Path(tempfile.mkdtemp(prefix='Unity-', dir=builds))
    target.mkdir(exist_ok=True)
    for name in (ZIP, 'Lune-Unity-Project.zip'):
        archive = builds / name
        if archive.is_file() and not (target / name).exists():
            with zipfile.ZipFile(archive) as z:
                if name == ZIP and 'Lune.app/Contents/Frameworks/UnityPlayer.dylib' not in z.namelist():
                    continue
                if name != ZIP and 'Lune/ProjectSettings/ProjectVersion.txt' not in z.namelist():
                    continue
            archive.rename(target / name)
    old.rename(target / old.name)
    print('Unity版を保管しました', target, flush=True)
    return target / old.name


def install(app, dest):
    dest.parent.mkdir(parents=True, exist_ok=True)
    if dest.is_symlink():
        raise RuntimeError('出力先はリンクです。既存アプリを保持しました。')
    previous = None
    if dest.exists():
        if active(dest):
            print('プレイ中のアプリを保持しました。検証済みの新版', app)
            return False
        if dest.name == 'Lune.app':
            previous = relocate_unity(dest.parent)
        if previous is None:
            if info(dest)['CFBundleIdentifier'] not in (BUNDLE, BUNDLE.removesuffix('metal')+'preview'):
                raise RuntimeError('出力先に別のアプリがあります。')
            previous = app.parent / 'Previous.app'
            if previous.exists():
                raise RuntimeError('退避先が使用中です。')
            dest.rename(previous)
    try:
        app.rename(dest)
        verify(dest)
    except BaseException:
        if dest.exists() and not app.exists():
            dest.rename(app)
        if previous and not dest.exists():
            previous.rename(dest)
        raise
    if previous:
        print('旧版', previous)
    print('検証済みのアプリ', dest)
    return True


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--force', action='store_true')
    parser.add_argument('--preview', action='store_true')
    parser.add_argument('--verify', type=Path, metavar='APP')
    parser.add_argument('--restore', type=Path, metavar='PREVIOUS_APP')
    parser.add_argument('--version', default=DEFAULT_VERSION)
    parser.add_argument('--release-stage', type=Path)
    parser.add_argument('--commit')
    args=parser.parse_args()
    work = ROOT / 'Artifacts'
    work.mkdir(exist_ok=True)
    if args.release_stage:
        if (not re.fullmatch(r'(?:[a-f0-9]{40}|[a-f0-9]{64})', args.commit or '') or
                args.preview or args.verify or args.force or args.restore):
            parser.error('配布ビルドには --commit を指定してください。')
        stage = args.release_stage.resolve()
        stage.mkdir(parents=True)
        app = assemble(ROOT, stage, args.version, fingerprint(ROOT), args.commit, developer_identity())
        distribution_check(app, ticket=False)
        smoke(app, stage / 'check')
        return
    if args.verify and args.restore:
        parser.error('--verify と --restore は併用できません。')
    if args.verify:
        smoke(args.verify, Path(tempfile.mkdtemp(prefix='Metal-check.', dir=work)))
        return
    dest = ROOT / 'Builds/Lune.app'
    if args.preview:
        dest = Path(os.environ.get('LUNE_BUNDLE',ROOT / 'Builds/LunePreview.app')).absolute()
        if dest.name != 'LunePreview.app':
            raise RuntimeError('プレビューの出力名は LunePreview.app にしてください。')
    with (work / 'metal-build.lock').open('a') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        if args.restore:
            if args.preview or args.force:
                parser.error('--restore は単独で指定してください。')
            stage = Path(tempfile.mkdtemp(prefix='Metal-restore.', dir=work))
            app = stage / 'Lune.app'
            verify(args.restore)
            run(['/usr/bin/ditto', args.restore.resolve(), app])
            smoke(app, stage / 'check')
            install(app, dest)
            return
        digest = fingerprint(ROOT)
        if dest.exists() and not args.force:
            old = info(dest)
            if old.get('LuneSourceDigest')==digest and old.get('CFBundleShortVersionString')==args.version:
                try:
                    verify(dest)
                    print('ゲームの変更なし。検証済みのアプリを維持します。', dest)
                    return
                except RuntimeError:
                    print('署名の再検証に失敗したため再作成します。')
        stage = Path(tempfile.mkdtemp(prefix='Metal-build.', dir=work))
        app = assemble(ROOT, stage, args.version, digest, preview=args.preview)
        smoke(app, stage / 'check')
        if fingerprint(ROOT)!=digest:
            raise RuntimeError('検証中にゲームが変更されました。更新を保留しました。')
        install(app,dest)


if __name__ == '__main__':
    try:
        main()
    except (OSError,RuntimeError,ValueError,subprocess.SubprocessError) as error:
        sys.exit(f'Metal ビルド失敗　{error}')
