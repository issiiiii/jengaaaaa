# jengaaaaa

Unityで作成したジェンガのプロトタイプです。

## Unityで開く

1. Unity Hubの「プロジェクト」で、このリポジトリのフォルダーを開きます。
2. プロジェクトのエディターバージョンは `ProjectSettings/ProjectVersion.txt` で確認できます。現在の記録は Unity `6000.1.0f1` です。Unity 6.1 系で既知のセキュリティ問題を修正したバージョンは [`6000.1.17f1`](https://unity.com/releases/editor/whats-new/6000.1.17f1) です。
3. UnityのProjectウィンドウで `Assets/Scenes/SampleScene.unity` を開き、上部の ▶（Play）を押します。

## 変更をGitHubにプッシュする

Unityで変更を保存し、プロジェクトのフォルダーでPowerShellを開きます。READMEだけを更新したときは、以下の手順で送れます。

```powershell
git remote -v
git status -sb
git add -- README.md
git diff --cached --stat
git commit -m "Document the Unity project"
git push
```

- `git remote -v` はGitHubへの接続先をURL付きで表示します。
- `git status -sb` はブランチ名と変更状況を短く表示します。
- `git add -- README.md` はREADMEを次のコミットの対象にします。`--` より後ろはファイル名として扱います。
- `git diff --cached --stat` は次のコミットに入るファイルと追加・削除された行数を表示します。
- `git commit -m` はステージした変更を、指定したメッセージ付きで記録します。
- `git push` はローカルのコミットを、設定済みのGitHubブランチへ送ります。

Unityの変更を送るときは、`git add` で変更した `Assets/`、`Packages/`、`ProjectSettings/` 内のファイルを指定します。アセットに対応する `.meta` ファイルも一緒に追加します。

### 初回に使ったコマンド

PC側のUnityプロジェクトとGitHub側のREADMEは、別々の初回コミットから始まりました。以下は、その2つの履歴を最初に合流させたときのコマンドです。

```powershell
git fetch origin
git merge origin/main --allow-unrelated-histories -m "Merge GitHub initial commit"
git push -u origin main
```

`fetch` はGitHub側の履歴を取得し、`merge` はそれをPC側の履歴に取り込みます。`--allow-unrelated-histories` は共通の祖先がない履歴を合流させる指定です。`push -u` でPC側の `main` とGitHub側の `main` を対応付けたので、以後は `git push` で送れます。
