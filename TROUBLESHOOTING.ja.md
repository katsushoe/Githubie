# トラブルシューティング

[English](TROUBLESHOOTING.md) | [日本語](TROUBLESHOOTING.ja.md)

## 2.0 ユーザーホスト

2.0の導入・配置・CLI・MCP登録・自動起動・安全条件・削除/復旧は[ユーザーホスト正本](USER_HOST.ja.md)を使用してください。バイナリは `C:\Githubie`、可変データはユーザー別です。旧Service設定・Tokenを自動取り込みせず、Repositoryと認証を再登録します。`configure codex|claude` は秘密を含まないstdio接続を登録します。

サインイン後にトレイが表示されない場合は、`githubie host status` と `githubie autostart status` を実行します。ホストは `githubie host start` で起動できます。自動起動が `disabled` なら `githubie autostart on` を実行してください。2.2.7.0以前はHKCUの `Run` を使うため、サインイン時にエクスプローラーが異常終了すると起動されません。以降の版はタスクスケジューラの `Githubie.UserHost-<ユーザーSID>` を使い、前回の実行時刻と結果もそこで確認できます。

## 1.x の参照・復旧資料

以下のService配置・直接Token入力・導入手順は1.x向けです。2.0では上記正本を優先してください。変更していない型付きMCP Toolの引数・結果schemaは2.0でも使用します。過去の受入記録は、その記載版の結果です。

## ローカルcommitの状態確認

| エラー | 対処 |
| --- | --- |
| `detached_head` | 意図した既存branchへ明示的に切り替えてください。Githubieはbranchを自動作成・切替しません。 |
| `current_branch_changed` / `expected_head_mismatch` | 現在branch・HEAD・diffを読み直してからcommitを準備してください。 |
| `repository_busy` | 他操作のlockまたはindexが利用できない状態です。所有者を確認し、稼働中のlockを削除して迂回しないでください。 |
| `commit_in_progress` | 進行中のmerge/rebase/cherry-pick/revertを専用手順で完了または中止してください。 |
| `commit_result_unknown` | branch HEAD・index・reflogを照合して復旧し、commitを自動再送しないでください。 |

MCP Toolの`error.code`一覧と、原因・対処法を記載する。エラー形式は共通で以下。

```json
{
  "ok": false,
  "operation": "push",
  "repository": "hataori",
  "data": null,
  "error": { "code": "protected_branch", "message": "Direct push to a protected branch is not allowed." }
}
```

## Repository / Local Path関連

| error.code | 原因 | 対処 |
| --- | --- | --- |
| `repository_not_found` | `repository`パラメータが未登録のRepository ID | `list_projects`で登録済みIDを確認する。`github_push`のエラーでは`error.candidates`も確認する |
| `repository_not_allowed` | Repository IDの形式は正しいがAllowlistに存在しない | `list_projects`で候補を確認し、必要ならRepositoryを登録する |
| `local_root_not_found` | 設定済み`local_root`がファイルシステム上に存在しない | パスを修正するか、リポジトリを再クローンする |
| `git_metadata_not_found` | `local_root`直下に`.git`がない | 正しいGitリポジトリのルートを指しているか確認する |
| `reparse_point_detected` | `local_root`の経路にsymlink/junctionが含まれる | Local Path Security上意図的に拒否している。実体パスを直接指定する |
| `provider_remote_mismatch` | 指定・登録したRemoteのURLが`github.com/<owner>/<repo>`と一致しない | ローカルRemote URLを設定値に合わせて修正する、`github_owner`/`github_repo`を修正する、または正しいRemote名を`remote`に指定する |
| `provider_remote_not_found` | 指定・登録したRemoteがない、または登録Repositoryと一致するHTTPSのRemoteがない | `git remote add github-origin-https https://github.com/OWNER/REPOSITORY.git`でRemoteを追加する |
| `provider_remote_ambiguous` | 登録Repositoryと一致するRemoteが複数あり、`github-origin-https`でも決まらない | `remote`を指定する、または1つを`github-origin-https`へ改名する |

## Git実行関連

| error.code | 原因 | 対処 |
| --- | --- | --- |
| `git_not_found` | `git`実行ファイルがPATHにない | Git for Windowsを導入しPATHを通す（`githubie.exe doctor`の`[NG] Git`で切り分け可能） |
| `git_failed` | Gitコマンド失敗を安全に分類できなかった | `diagnostic`と`exit_code`を確認し、必要なら`correlation_id`で監査ログの対応事象を特定する |
| `authentication_failed` / `permission_denied` | 認証情報または権限が不足している | 保存済み認証情報とRepository権限を確認する |
| `network_error` | DNS、Proxy、TLSまたは通信に失敗した | 接続状態を確認してから再試行する |
| `remote_unavailable` | RemoteまたはRemote refを利用できない | 設定済みRepository、Remote、refを確認する |
| `non_fast_forward` | Remote変更によりfast-forwardできない | fetch後にRemote変更を統合して再試行する |
| `provider_remote_not_found`（`error.provider.code`が`remote_https_required`）／登録時の`remote_https_required` | Git RemoteがSSH形式になっている | `git remote set-url <remote> https://github.com/OWNER/REPOSITORY.git`でHTTPS形式へ変更する |
| `repository_already_exists` | `github_repository_create`で同名のGitHub Repositoryが既に存在する | 別の名前を指定するか、既存Repositoryを`github_repository_register`で登録する |
| `remote_already_configured` | `github_repository_create`は既存の`origin`を書き換えない | 既にGitHubを指すRepositoryは`github_repository_register`で登録する |
| `token_unavailable` | Repository IDのTokenが保存されておらず、入力もされなかった | ownerへRepositoryを作成できるTokenを入力して再実行する |
| `permission_denied`（Repository作成） | Tokenにユーザー／OrganizationへのRepository作成権限がない | `error.diagnostic`を確認し、作成権限のあるTokenを使う |
| `timeout` | Gitコマンド（fetch/pull/push）が既定時間内に完了しなかった | ネットワーク状態を確認する。大きなリポジトリでは再試行する |
| `working_tree_dirty` | `require_clean_working_tree=true`でWorking Treeに未コミット変更がある | ローカルでcommitまたはstashしてから再実行する |
| `branch_protection_denied` | Branch保護またはRepository Rulesetが履歴訂正を拒否した | 対象refのRulesetとforce-push許可を確認する |
| `token_permission_denied` | TokenにRepository書込み権限がない | Token権限を更新し、`auth test`を実行する |
| `workflow_permission_denied` | Workflowファイル更新に必要な権限がない | TokenへWorkflow更新権限を付与する |
| `lease_conflict` | 計画後にRemote refが変化した | fetch後、現在のRemote SHAでdry-runから再実行する |
| `atomic_not_supported` | Remoteがatomic pushに対応していない | 部分更新へ切り替えず処理を中止する仕様のため、Remote側の対応を確認する |

`repo status`と`github_repository_status`は、最大20件の`working_tree_changes`としてPorcelain状態コード2文字とRepository相対Pathだけを返し、本文は返さない。対話ユーザーのGlobal Git除外だけで無視されるファイルはLocalSystemサービスでは検出される場合があるため、全実行Identityで除外する運用ファイルはRepositoryの`.gitignore`へ記載する。
| `branch_not_allowed` | 現在のBranchが`direct_push_branches`/Pull対象Branchに含まれない | 許可Branchへ切り替えるか、設定を見直す |
| `protected_branch` | `protected_branches`に含まれるBranchへ直接Pushしようとした | PR経由（`github_pr_create` → `github_pr_merge`）で更新する。設定からの解除手段はMCP Toolに存在しない |
| `nothing_to_push` | ローカルCommitがRemoteより先行していない | 変更を先にcommitする |
| `non_fast_forward` | `github_pull`がFast-forwardできない | ローカルで手動rebase/mergeしてから再実行する（Version 1は自動merge/rebaseしない） |

## GitHub API関連

| error.code | 原因 | 対処 |
| --- | --- | --- |
| `branch_not_found` | `github_branch_get`等で指定したBranchがGitHub上に存在しない | Branch名を確認する（`github_branch_list`） |
| `branch_source_invalid` | 作成元がnull・空文字・空白 | `source`へBranch名または完全な40桁コミットSHAを明示する。暗黙の既定値はない |
| `branch_source_not_found` | 指定した作成元コミットが対象Repositoryに存在しない | Repositoryと完全なSHAを確認する。Branchは未作成 |
| `authentication_failed` | Personal Access Tokenが未登録、または無効（GitHub側でRevoke済み等） | `githubie.exe auth set <repository>`で再登録し、`auth test`で確認する |
| `workflow_not_allowed` / `workflow_ref_not_allowed` | WorkflowまたはrefがRepository Policyの許可外 | `workflows`設定を確認し、Policy変更が必要なら対話承認付き更新を行う |
| `workflow_input_invalid` | 未定義key、型、必須値、文字数がschema不適合 | Workflowごとのinput schemaへ合わせる |
| `workflow_concurrency_limit` | 設定済み同時実行上限へ到達 | 実行中の起動処理完了後に再試行する |
| `workflow_run_not_found` | Run IDが対象Repositoryに存在しない | RepositoryとRun IDを確認する |
| `workflow_run_correlation_failed` | 起動runを一意に特定できない | run一覧で手動確認し、曖昧性解消まで再起動しない |
| `permission_denied` | Tokenは有効だが対象操作の権限が不足 | Fine-grained PATの`Contents` / `Pull requests`権限を`Read and write`に見直す（[SECURITY.md](SECURITY.md)） |
| `token_scope_missing` | 必要なScope/Permissionが不足 | `permission_denied`と同様にToken発行時の権限を見直す |
| `github_api_error` | 上記以外のGitHub API側エラー、または応答が想定外の形式 | ログの`error_code`とGitHub側のステータスを照合する。GitHub側の障害情報も確認する |
| `rate_limited` | Primary Rate Limitを超過（`x-ratelimit-remaining: 0`） | Rate Limitのリセットを待つ。頻繁に発生する場合は呼び出し頻度を見直す |
| `secondary_rate_limited` | Secondary Rate Limit（Abuse Detection）に抵触 | しばらく間隔を空けてから再実行する |
| `pull_request_not_found` | 指定した`pull_request_number`が存在しない | PR番号を確認する（`github_pr_list`） |
| `pull_request_not_open` | Mergeしようとした PR が既にclosed/merged | 対象PRの状態を確認する |
| `pull_request_not_mergeable` | Conflictを確認済み | Conflictを解消してから再実行する |
| `mergeability_calculating` | `calculating_retryable`。GitHubが計算中または反映待ち | `retry_after_seconds`秒待って`github_pr_get`またはmergeを再実行する |
| `mergeability_unknown` | `unknown_retryable`。一時的に分類不能。mergeの409（Head branch変更等）もここに含まれる | `error.diagnostic`のGitHub応答を確認し、`retry_after_seconds`秒待って再確認する |
| `pull_request_blocked` | 必須review・check・draft・branch規則等で拒否 | 必須条件を満たしてから再実行する |
| `pull_request_merge_rejected` | GitHubがmergeableと判定しながらmerge APIが405で拒否（merge方式の不許可、Repository規則等）。再試行では解消しない | `error.diagnostic`のGitHub HTTP statusと`message`を確認し、原因を解消してから再実行する |
| `pull_request_route_not_allowed` | Source/Destinationが`develop_branch → main_branch`以外 | 許可経路のPRのみ操作対象にする。経路自体を変えたい場合は設定の`develop_branch`/`main_branch`を見直す |
| `pull_request_state_not_allowed` | マージ済みPRをクローズまたは再オープンしようとした | 対象PRの現在状態を確認する |
| `pull_request_comment_invalid` | コメント本文が空、または65,536文字を超えている | 有効な長さの本文を指定する |
| `pull_request_review_invalid` | Review本文が65,536文字超、または変更要求の本文が空 | 有効な本文を指定する。変更要求では本文を省略しない |
| `tag_not_found` | `github_tag_get`で指定したTagがGitHub上に存在しない | Tag名を確認する（`github_tag_list`） |
| `tag_invalid` | Tag名が`tag_pattern`に一致しない | 命名規則（既定は`^v[0-9]+\.[0-9]+\.[0-9]+.*$`）に沿ったTag名にする |
| `tag_in_use_by_release` | 削除しようとしたGitHubの仮Tag（`untagged-…`）を公開済みReleaseが使っている | 先に`github_release_update`の`tag_name`でReleaseを正しいTagへ付け直してから削除する |
| `tag_already_exists` | 同名Tagが既に存在する | 別のTag名にするか、既存Tagを確認する。削除が必要なら`github_tag_delete`を使う |
| `release_not_found` | 指定したTagまたはRelease IDが存在しない | `github_release_list`で確認する |
| `release_already_exists` | 同じTagに別のReleaseまたは公開済みReleaseがある | 既存Releaseを取得し、更新または成果物追加Toolを使う |
| `release_asset_already_exists` | 同名成果物が既にある | 対象を除外するか、意図した置換時だけ`replace_existing=true`を指定する |
| `release_asset_invalid` / `release_asset_not_found` / `release_upload_failed` | 成果物の場所、種類、存在、Uploadに失敗した | Repository配下のMSI、ZIP、`.sha256`、`SHA256SUMS.txt`、`.ps1`を1～10件指定し、draftのまま再試行する |
| `tag_target_not_allowed` | Tag対象Branchが`tag_target_branch`と異なる | 既定では`main` HEADのみ許可。設定を確認する |
| `network_error` | GitHub REST APIへの接続に失敗した | ネットワーク疎通・プロキシ設定を確認する |
| `timeout`（GitHub API） | GitHub REST API呼び出しが既定時間内に完了しなかった | 再実行する。継続する場合はGitHub側の状態を確認する |

## 起動・疎通に関する問題

| 症状 | 原因 | 対処 |
| --- | --- | --- |
| `Githubie.Server.exe`が起動直後に終了する | `githubie.json`が存在しない/不正、または非Windows環境（DPAPI要件） | 表示されたエラーダイアログと、`githubie.exe logs`が表示するディレクトリのログを確認する（`Githubie.Server.exe`はコンソールを持たないため標準エラー出力は表示されない）。`config check`で事前検証する |
| `githubie.exe mcp status`が`[NG] MCP endpoint unreachable` | Serverが未起動、または`mcp_port`/`mcp_path`が設定と不一致 | `githubie.exe status`でService状態、`config show`でPort/Pathを確認する |
| CLIのヘルプ等で日本語が文字化けする | ターミナルの codepage がUTF-8以外 | `githubie.exe`はConsole出力をUTF-8に固定しているため、通常は発生しない。発生する場合はターミナル側のフォント/codepage設定を確認する |
| `auth set`が`[NG] IoError`で失敗する | MSIでインストールした直後の環境で、`data\secrets`ディレクトリのACLに管理者でも変更できない制限が残っている場合がある（[docs/adr/0013](docs/adr/0013-msi-directory-acl-grants.md)で修正済み） | v1.0.0.0以降のMSIを使用しているか確認する。旧バージョンの場合は管理者で`icacls "<install-root>\data\secrets" /inheritance:r /grant:r Administrators:F /grant:r SYSTEM:F`を実行してから再試行する |
| `auth set`直後の`auth test`が`AuthenticationFailed`になる | マスク入力へのペーストが二重に入ってTokenが破損した可能性がある（保存されたファイルサイズが想定より大きい） | `auth delete`後に`auth set`をやり直す。1.0.0.0以降は入力後に文字数が表示されるため、明らかに長すぎる場合は貼り付け方法を見直す |

## それでも解決しない場合

`githubie.exe logs`でログディレクトリを確認し、該当日付の`githubie-yyyyMMdd.log`から`error_code`と前後の文脈を確認する。監査ログにはSecretを含まないため、ログ自体の共有は問題ない。
# 承認画面の診断

Repository登録または履歴訂正が`approval_unavailable`を返した場合は、Githubieの日次ログを確認します。対話セッション取得失敗、プロセス起動失敗、承認プロセスの空応答は別々に記録されます。コンソール接続とリモートデスクトップ接続のどちらでも、アクティブなWindowsセッションが承認画面の表示先になります。表示済み画面への未応答だけが`approval_timed_out`となり、起動失敗や通信異常を`approval_denied`として扱いません。
