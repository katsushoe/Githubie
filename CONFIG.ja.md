# 設定

[English](CONFIG.md) | [日本語](CONFIG.ja.md)

`<install-root>` はユーザーが選択した実際のインストール先です（既定は `C:\Githubie`）。設定は実行ファイルの `bin` の親にある `config\githubie.json` 一つだけを使用します。

## 2.0 ユーザーホスト

2.0の導入・配置・CLI・MCP登録・自動起動・安全条件・削除/復旧は[ユーザーホスト正本](USER_HOST.ja.md)を使用してください。バイナリは `<install-root>`、可変データはユーザー別です。旧Service設定・Tokenを自動取り込みせず、Repositoryと認証を再登録します。`configure codex|claude` は秘密を含まないstdio接続を登録します。

## 1.x の参照・復旧資料

以下のService配置・直接Token入力・導入手順は1.x向けです。2.0では上記正本を優先してください。変更していない型付きMCP Toolの引数・結果schemaは2.0でも使用します。過去の受入記録は、その記載版の結果です。

`githubie.json`の全項目と検証ルールを記載する。読み込みは`Githubie.Infrastructure.Configuration.JsonGithubieOptionsLoader`が行い、プロパティ名はすべてsnake_caseで統一する。JSON中の未知プロパティ・コメント・末尾カンマは拒否する。

サンプルは[githubie.example.json](githubie.example.json)を参照する。

MCPのRepository設定Toolは設定ストアに登録済みの値を扱う。応答は明示した項目のみで、資格情報、ローカルPath、GitHub識別情報、workflow入力、Moyai対応付けを返さない。

## ファイル配置

唯一の本体設定は `<install-root>\config\githubie.json` です。省略時もこのファイルを読み、別の明示パスは拒否します。実行中のバイナリのbinディレクトリの親から解決し、カレントディレクトリには依存しません。ユーザープロファイルやカレントディレクトリへのフォールバックはありません。

```powershell
& "D:\Apps\Githubie\bin\Githubie.Server.exe" "D:\Apps\Githubie\config\githubie.json"
& "D:\Apps\Githubie\bin\githubie.exe" --config "D:\Apps\Githubie\config\githubie.json" config check
```

## ルート項目

| キー | 必須 | 型 | 既定値 | 説明 |
| --- | --- | --- | --- | --- |
| `mcp_port` | 必須 | integer（1～65535） | なし | MCP Endpointの待受Port。付属Sampleは`45460`を指定する |
| `mcp_path` | 必須 | string（`/`始まり） | なし | MCP EndpointのPath。付属Sampleは`/mcp`を指定する |
| `provider_authentication` | 任意 | object | なし | Moyai Provider AssertionのTrust、Replay、Project対応設定。Serverを`--moyai`付きで起動した場合だけ使用し、既定の単体動作モードでは無視する |
| `repositories` | 必須 | object | なし | SQLiteへの初回移行用Entry。Database初期化後のJSON変更は再取込みしない |

## `provider_authentication`項目

`issuer`は空ではない`moyai:`識別子、`protocol_version`は`1`とする。`assertion_lifetime_seconds`は30～300、`clock_skew_seconds`は0～60とする。`trust_bundle_path`と`replay_database_path`には異なる絶対Pathを指定する。`projects`はGithubieのRepository IDを、それぞれ異なる空でないMoyai Project UUIDへ明示対応させる。Assertion Claimからこの管理者設定を作成・上書きしない。この設定を編集せずに対応付けることもできる。`github_repository_register`の`moyai_project_id`、または`github_repository_moyai_project_set`を使うと、対話Desktop承認後にUUIDをRepository登録へ保存し、直ちに有効にする。この項目の管理者設定が優先し、1つのUUIDは1つのRepositoryにだけ対応付けられる。動作モードはこの項目の有無ではなくServerの起動引数で決まる。`--moyai`なしでは単体動作となりAssertionを検証しない。`--moyai`付きではこの項目が必須となる。Project対応のないRepository（`github_repository_create`で作成した直後など）があってもサービスは起動し、そのRepositoryへのMoyai要求は`auth_project_mismatch`で拒否し、直接呼び出しは`direct_connection`に従う。起動ログと`githubie config check --moyai`は警告として報告する。Moyai連携モードでは、`Authorization`と`X-Moyai-Operation-Id`のどちらも持たないRepository Tool呼び出しをローカル直接呼び出しとし、Moyai Consumer Contractの`direct_connection`に従って扱う。`--moyai`だけ（`read_only`、既定）では、Scopeが`repository.read`だけのToolを許可し、ほかのRepository Toolは`auth_assertion_missing`で拒否する。`--moyai --direct-unrestricted`（`unrestricted`）では、単体動作と同じくすべてのRepository Toolを、従来のRepository Policyと対話承認のもとで許可する。`require_assertion`（boolean、既定`false`）を`true`にすると、`--direct-unrestricted`がない限り読み取りの直接呼び出しも拒否する。どちらかのHeaderを持つ要求は常にMoyai要求として検証し、直接呼び出しへ切り替えない。`github_provider_capabilities`は`authentication.integration_mode`（`standalone`／`moyai`）と`authentication.direct_connection`（`read_only`／`unrestricted`）を返し、起動ログにも両方を記録する。

Trust BundleはMoyai公開署名鍵のsnake_case JSON配列、Replay DatabaseはServerが初期化する専用SQLite Fileである。PathまたはProject対応の変更後は`config check`とService再起動を行う。

## `repositories.<id>`項目

Repository IDはItogurumaのProject Inbox ID規則に合わせ、保存値を`^[a-z][a-z0-9]*$`、最大128文字とする。登録・名称変更の入力はInvariant lowercaseへ正規化し、検索時は大文字小文字を区別しない（`Githubie.Application.Repositories.RepositoryId`で検証）。MCP Agentはこの内部IDだけを指定し、`github_owner` / `github_repo` / `local_root`を自由指定できない。
Upgrade時は旧規則`^[A-Za-z0-9._-]+$`のIDから`.`、`_`、`-`を除去し、Invariant lowercaseへ変換して移行する。変換結果が不正または重複する場合は、Repositoryを暗黙選択せず起動を停止する。

| キー | 必須 | 型 | 既定値 | 説明 |
| --- | --- | --- | --- | --- |
| `github_owner` | 必須 | string | なし | 空ではないGitHub User名またはOrganization名 |
| `github_repo` | 必須 | string | なし | 空ではないGitHub Repository名 |
| `local_root` | 必須 | string | なし | 実在するLocal Repository Root。`.git`を必要とし、reparse pointを拒否する |
| `remote` | 必須 | string | なし | Git操作で最初に使うRemote名。Sampleは`origin`。URLが登録Repositoryを指さなければ`provider_remote_mismatch`とする。空文字列ではURLによる自動解決を行う（ADR 0032）。Tool引数`remote`の指定が優先する |
| `develop_branch` | 必須 | string | なし | 許可するPR経路のSource Branch |
| `main_branch` | 必須 | string | なし | 許可するPR経路のDestination Branch |
| `direct_push_branches` | 必須 | string[] | なし | `github_push`を許可するBranch一覧 |
| `pull_branches` | 必須 | string[] | なし | `github_pull`を許可するBranch一覧 |
| `protected_branches` | 必須 | string[] | なし | Direct Pushを拒否するBranch一覧 |
| `tag_target_branch` | 必須 | string | なし | Tag作成を許可するTarget Branch |
| `tag_pattern` | 必須 | string | なし | Tag名を検証する有効な正規表現 |
| `merge_method` | 必須 | string | なし | `merge`、`squash`、`rebase`のいずれか |
| `require_clean_working_tree` | 必須 | boolean | なし | `true`なら未Commit変更があるPushを拒否する |
| `workflows` | 任意 | object | `{}` | 起動可能workflowごとの許可ref、input schema、同時実行数、run関連付けtimeout |
| `commit_author_name` / `commit_author_email` | 任意 | stringの組 | なし | 登録Repository単位で保持するCommit作成者。両方同時に指定する |

Workflow Policyは`allowed_refs`を必須とし、input型は`string`／`boolean`／`integer`、`max_length`は1～4096とする。`max_concurrent`は1～10、`correlation_timeout_seconds`は1～120。`github_repository_update`による変更は対話承認を必要とする。

初期Pull Request経路は`develop_branch → main_branch`です。登録済み経路は承認付きの`github_repository_settings_update`で変更でき、PR作成時は登録された経路だけを指定できます。

通常・選択差分のローカルcommitは、保護ブランチや任意のfeatureブランチを含む現在チェックアウト中のブランチだけへ記録します。ローカルcommit許可リスト、直接push許可、PR経路への登録は要求しません。Repository/Path検証・認証・作者・監査は維持します。detached HEAD、branch/HEAD変更、他操作のindex/ref lockでは別ブランチへ切り替えず拒否します。成功時は`data.branch`と`data.commit_sha`を返し、pushしません。push・pull・PR merge・履歴書き換えの既存制限は維持します。[ADR 0039](docs/adr/0039-current-branch-local-commits.md)を参照してください。

Repository登録とPolicyの正本は`<install-root>\data\githubie.db`とする。`github_repository_register`は既存Local Git Repositoryを実行中にSQLiteへ追加する。`github_owner`と`github_repo`は指定remote URLから導出し、対話Desktop承認を必要とする。指定remoteは`https://github.com/OWNER/REPOSITORY.git`形式に限定し、SSH形式は拒否する。Service再起動は不要である。

登録時に`commit_author_name`と`commit_author_email`を指定できる。省略時はRepositoryローカルの`user.name`と`user.email`が有効なら登録情報へ保存する。Service実行アカウントのGlobal Git設定は参照しない。既存登録には対話承認付きの`github_repository_update`で両方を設定できる。保存値がない既存登録はRepositoryローカルの設定を使用できる。どちらにも両方の値がなければ、`github_repository_commit`はFileをStageする前に`author_identity_missing`を返す。

更新後の初回起動時に、検証済みの`repositories` Entryをトランザクション内で取り込む。移行Marker作成後は古いJSONによるDatabaseの上書きを行わない。移行とBackupの確認まではJSONを保持し、その後の変更にはRepository管理操作を使用する。

## 検証ルール

`config check`（および起動時のComposition Root）は以下を検証する。

- JSON構文・スキーマ違反（`InvalidJson`）
- `mcp_port`が1〜65535の範囲外（`InvalidMcpPort`）
- `mcp_path`が空または`/`始まりでない（`InvalidMcpPath`）
- Repository IDが命名規則違反（`InvalidRepositoryId`）
- `github_owner` / `github_repo` / `local_root`が空（`InvalidGitHubOwner` / `InvalidGitHubRepo` / `InvalidLocalRoot`）
- `develop_branch` / `main_branch`が空（`InvalidBranchName`）
- `tag_pattern`が不正な正規表現（`InvalidTagPattern`）
- `merge_method`が`merge` / `squash` / `rebase`以外（`InvalidMergeMethod`）
- Workflow Policy、ref、input schema、同時実行数、timeoutが不正（`InvalidWorkflowPolicy`）

`githubie.exe config check`はJSONと初回移行用Entryについて、`local_root`と`.git`の実在も確認する。実際に有効なSQLite登録は`githubie.exe repo list`および`doctor`で確認する。

## Personal Access Token

Tokenは`githubie.json`に含めない。`githubie.exe auth set <repository-id>`でDPAPI（LocalMachineスコープ）暗号化のうえ`<install-root>\data\secrets\<repository-id>.token`へ1ファイル/Repositoryで保存する。詳細は[SECURITY.md](SECURITY.md)を参照する。

## `local_commit_branches`（廃止済み互換入力）

`local_commit_branches`は廃止済みです。旧JSONの配列（例：`"local_commit_branches": ["develop"]`または`[]`）は互換読込のみ受け付け、破棄して保存時は出力しません。許可判定にもRepository Settingsにも使いません。SQLiteの未使用旧列は保持します。新規設定では省略してください。

## 唯一の本体設定（2.1.0.0）

読込・保存先は `<install-root>\config\githubie.json` だけです。`user_host` に `moyai_integration`（省略時false）・`direct_unrestricted`（false）・`autostart_enabled`（true）を保存します。`direct_unrestricted=true` には `moyai_integration=true` が必要です。旧起動モード引数はJSONで有効な値の再指定だけを許可します。旧プロフィール内の `githubie.json`・`host.json`・`startup.json` は読まず、新規作成・自動統合もしません。

`user_host.startup_update_enabled`（省略時true）は、MSIで導入した対話型ホストの起動時に、署名付きの新しい安定版を自動で適用する設定です。タスクトレイの設定画面で変更できます。

共有の自動起動設定は、setup/logon時に現在ユーザーのログオンタスク（タスクスケジューラの `Githubie.UserHost-<ユーザーSID>`）へ反映します。ON/OFF変更には正本ファイルの書込権限が必要です。他のJSON設定は保持し、保存・読戻し失敗時はタスクを元に戻します。他ユーザーは次のsetup/logon時に反映します。MSIは正本がない場合だけ初期JSONを作り、更新・アンインストール時も既存内容を保持します。旧1.x読込処理は新しい `user_host` を認識しないため、実機切替時に確認してください。既存正本をサンプルで上書きしないでください。判断の正本は[ADR0041](docs/adr/0041-single-canonical-configuration.md)と[ADR0055](docs/adr/0055-logon-task-autostart.md)です。識別・接続・DBファイルは実行データであり、別の本体設定ではありません。

## 同一Windowsユーザー認証（候補2.1.0.0）

唯一のJSONの `user_host.authentication_mode` に `windows_owner` を明示すると、所有者認証済みユーザーホスト接続でMoyai/nativeを同じWindowsユーザーとして扱います。省略値 `legacy` は従来動作を保持します。新規MSIの既定JSONは `windows_owner` を明示しますが、既存JSONは上書きしません。このモードは `--user-host` 専用で、旧Serviceでは拒否します。

全HTTP要求にschema1 discoveryの `X-Githubie-Session` と `X-Githubie-Generation` が必要です。ES256 Assertion・Issuer鍵・Project署名scope・legacy tokenは必須にしません。旧Moyai/direct設定とtrust資産は保持しますが、このモードの認可に使用しません。Repository/branch制限・本人承認・外部サービス資格・監査は維持します。監査主体はWindows所有SIDです。

Consumerは版と `github_provider_capabilities.authentication.owner_authentication` の明示契約・対象tool名を確認してから操作します。通常のcapabilityだけでは署名不要と判断できません。ownerモードへAuthorizationを渡すと403/`user_host_auth_mode_mismatch`、所有者資格・世代等の拒否は既存の403/`user_host_owner_rejected`です。別経路fallbackと結果不明mutationの自動再送を行いません。

正確なwire・能力フィールド・対象操作・エラーは[Windows owner認証v1](docs/specifications/windows-owner-authentication-v1.md)、設計判断は[ADR0042](docs/adr/0042-windows-owner-authentication.md)を参照してください。現在は契約提案・候補の段階です。Moyai Consumer合意/相互受入と通常環境切替は別工程で、実装候補を稼働中の設定へ自動適用しません。既存鍵・DB・trustを削除しないでください。

## PR公開元の専用許可

`pr_publication_source_branches`はRepository単位の任意string配列で、既定値は空（公開拒否）です。有効で重複しないlocal branch名に完全一致し、`pull_request_routes`も満たす場合だけPR公開できます。通常commit/直接pushは変わらず、旧`local_commit_branches`は自動移行しません。登録済み設定の更新・旧版復元条件は[公開契約](docs/specifications/pr-source-publication.ja.md)を参照してください。
