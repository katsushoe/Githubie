# リリース

[English](RELEASE.md) | [日本語](RELEASE.ja.md)

## 2.2.8.0

- サインイン時の自動起動を、HKCUの `Run` エントリからユーザー別のログオンタスク（タスクスケジューラの `Githubie.UserHost-<ユーザーSID>`）へ変更しました。`Run` はエクスプローラーが処理するため、サインイン時にエクスプローラーが異常終了するとトレイが起動しませんでした。
  - タスクは通常の権限で動き、登録に管理者権限は要りません。実行時間の制限はなく、バッテリー駆動時にも起動します。
  - 旧エントリは、ユーザー設定・次回の自動起動・ON/OFF変更のいずれかで自動的に移行し、タスクの読戻しを確認してから削除します。保存済みのON/OFFは変わりません。
  - 2.2.7.0以前へ戻す場合は、二重起動を避けるため先に `githubie autostart off` を実行してください。
- この版のMSIは未署名です。起動時の自動更新では適用されないため、更新するにはMSIを手動で導入してください。
- 検証: 自動テスト1,196件。実際のgitを使う統合テスト1件を除いてすべて合格し、その1件も単独の再実行で合格しました。今回の変更はgit操作に触れていません。実機で2.2.7.0から更新し、旧エントリがタスクへ移行すること、設定が変わらないこと、タスクからホストが起動することを確認しました。実際にサインインし直し、サインインの2秒後にタスクからホストが起動することも確認しました。

## 2.2.7.0

- リポジトリのTopics（GitHubのAbout欄に出る分類ラベル）を扱う `github_repository_topics_get` と `github_repository_topics_update` を追加しました（Cupperからの依頼、CR-2026-12-16-repository-topics）。
  - `github_repository_topics_get(repository)` は `{owner, repo, topics[]}` を返します。
  - `github_repository_topics_update(repository, topics[])` は、GitHubの `PUT /repos/{owner}/{repo}/topics` と同じく、Topicsを配列で丸ごと置き換えます。空の配列で全削除です。応答は取得と同じ形で、GitHubに保存されたTopicsを返します。
  - 各Topicは英小文字・数字・ハイフンだけの1〜50文字で、先頭は英小文字か数字です。最大20件で、重複は使えません。不正な値はGitHubへ送らずに `repository_topics_invalid`（`not_executed`）を返し、診断に最初の不正なTopicの位置（index）を示します。
  - 更新のAssertion ScopeはDescription更新と同じ（`provider.githubie.repository.description.write`）で、監査ログにも同じように記録します。Desktop承認は求めません。
  - CLI: `githubie repo topics get <repository>`、`githubie repo topics update <repository> <topic>...`。全削除はtopicの代わりに `--clear` を指定します。
  - `github_provider_capabilities` は `repository_topics: true` を返します。
- この版のMSIは未署名です。起動時の自動更新では適用されないため、更新するにはMSIを手動で導入してください。
- 検証: 自動テスト1,185件。Domain・Application・CLI・Serverはすべて合格しました。Infrastructureでは、全体実行のたびに実際のgitを使う統合テストが数件失敗し（失敗するテストは毎回異なります）、それぞれ単独で再実行すると合格しました。今回の変更はgit操作に触れていません。

## 2.2.6.4

- `github_provider_capabilities` が、未登録でも形式の正しいRepository IDに対して機能一覧を返すようにしました。これにより、`github_repository_create` の前に `repository_create` を確認できます（Moyaiからの依頼、CR-2026-12-12-provider-capabilities-before-create）。これまでは `repository_not_found` で失敗していましたが、`github_repository_create` に渡すIDは必ず未登録です。
  - 機能一覧はRepositoryごとに変わらないため、未登録のIDにも、登録済みのIDと同じホスト全体の機能一覧（`authentication.owner_authentication` を含む）を返します。
  - 新しい項目 `repository_registered` は、登録済みのIDなら `true`、未登録なら `false` です。登録済みのIDへの応答は、この項目が増えたほかは変わりません。
  - 未登録で形式が不正なIDは、`repository_not_found` ではなく `invalid_repository_id` で失敗します。
- この版のMSIは未署名です。起動時の自動更新では適用されないため、更新するにはMSIを手動で導入してください。
- 検証: 自動テスト1,161件すべてに合格しました。

## 2.2.6.3

- 2.2.6.2は単独では公開していません。2.2.6.2の変更（下記）もこの版に含みます。
- 承認画面（`Githubie.ApprovalPrompt`）が最前面に出たとき、別のアプリで入力中のキーに反応しないようにしました。これまでは**拒否**ボタンにフォーカスを置いて前面を取り、Escも拒否に割り当てていたため、ほかの画面へ打ったキーで、利用者が画面を見る前に約4秒で拒否されることがありました（2026-12-10、Moyaiからの報告）。表示から1.5秒間は**承認**・**拒否**ボタンを押せず、Esc・Enter・Spaceと画面を閉じる操作も受け付けません。最初のフォーカスはボタンではなく詳細欄に置きます。誤って拒否になる側の不具合で、誤って承認されることはありませんでした。
- `githubie host start`・`githubie host restart` の出力を取り込む呼出し元（PowerShellの変数代入、CIの手順など）が戻らなくなる不具合を修正しました。ホストのプロセスが呼出し元のハンドル（出力のpipeを含む）を引き継いでいたため、コマンドが `ready`・`restarted` を表示した後も呼出し元が待ち続けていました。ホストは呼出し元のハンドルを引き継がずに起動するようにしました。
- この版のMSIは未署名です。起動時の自動更新では適用されないため、更新するにはMSIを手動で導入してください。
- 検証: 自動テスト1,157件すべてに合格しました。

## 2.2.6.2

- ユーザーホストの再起動後に `githubie mcp stdio` が失敗し続ける不具合を修正しました。中継は起動時に読んだ接続情報を使い続けていたため、再起動後はホストに古い資格・世代として拒否されていました。`get_version` などのメタデータ要求は要求ごとに接続情報を読み直して成功しましたが、それ以外のツール呼び出し（fetch・状態取得・commit・push・PR作成など）は、MCPクライアントを再接続するまで `User host request failed. Inspect state before retrying a mutation.` で失敗していました。
  - ホストが所有者資格を拒否した場合、接続情報を読み直し、以後のすべての要求で新しい接続情報を使います。
  - 拒否されたツール呼び出しは自動で再送しません。ホストは実行前に拒否しているため、未実行で再送できることをエラーで返します。メタデータ要求は従来どおり1回だけ再送します。
- `USER_HOST.ja.md` に、`data\host-state.json` は最後の起動の記録で、停止後も `ready` が残ることがある旨を記載しました。稼働しているかは `data\connection.json` と `githubie host status` で判断してください。
- この版のMSIは未署名です。起動時の自動更新では適用されないため、更新するにはMSIを手動で導入してください。
- 検証: 自動テスト1,151件すべてに合格しました。

## 2.2.6.1

- GitHub側ブランチ保護の不具合を修正しました（Moyaiの実GitHub受入で判明）。
  - GitHubは無効なstatus check・PRレビュー・push制限を応答から省略します。これを欠落として扱っていたため、Githubieで作成した保護を `github_branch_protection_get` で読むと `policy: null`・`can_update: false` になり、作成・更新の結果も `branch_protection_result_unknown` になっていました。欠落は無効として読むようにしました。
  - `github_branch_protection_delete` は、正規化設定を返せないルールでも、GitHubの応答からURL項目を除いた内容を承認画面に表示し、承認後に解除できるようにしました。解除は既存設定を保持しないためです。
  - 新規作成で必須項目が足りない場合は、既定値で補わず `branch_protection_invalid_input`（`not_executed`）を返し、不足している引数名（`require_pull_request` など）を診断に示します。これまでは理由を示さない `branch_protection_unsupported_policy` でした。
- この版のMSIは未署名です。起動時の自動更新では適用されないため、更新するにはMSIを手動で導入してください。
- 検証: 自動テスト1,148件すべてに合格しました。

## 2.2.6.0

- トレイアイコンの右下に、サーバーの状態を示す丸いランプを表示します。HTTPサーバーの稼働中は緑、停止・起動中・停止処理中はグレーです。色はItoguruma・Moyai・Kotodamaと共通で、「Server → 状態」のLEDも同じ緑とグレーに揃えました。ツールチップに状態（例: `Githubie - サーバー稼働中`）を表示します。ADR 0054を参照してください。
- この版のMSIは未署名です。起動時の自動更新では適用されないため、更新するにはMSIを手動で導入してください。
- 検証: 自動テスト1,140件すべてに合格しました。

## 2.2.5.1

- `github_tag_delete` で、GitHubがdraft ReleaseのTagを置き換えた際に自動で作る仮Tag（`untagged-`と小文字16進20桁）を削除できるようにしました。`tag_pattern` に合うTagの扱いは従来どおりです。公開済みReleaseが使っている仮Tagは `tag_in_use_by_release` で拒否します。Tag作成の規則は変わりません。ADR 0053を参照してください。
- この版のMSIは未署名です。起動時の自動更新では適用されないため、更新するにはMSIを手動で導入してください。
- 自動テストは全1,128件に合格しました。

## 2.2.5.0

- `githubie mcp stdio`／`githubiemcp stdio` が標準入力をUTF-8として読むようにしました。これまでは日本語Windowsでコンソールの入力コードページ（932）で読んでいたため、日本語などASCII以外の文字を含む引数（Release本文、PRの本文・コメント、commitメッセージ、選択commitのpatchなど）でJSONが壊れ、中継が終了して `Connection closed` になっていました。解析できない行や形式の誤った要求にはJSON-RPCのエラー応答を返し、中継は続行します。
- `github_release_update` に `tag_name` を追加し、既存Releaseを既存Tagへ付け直せるようにしました。付け直し先はTag Policyに合い、GitHub上に存在するTagに限ります。
- draft Releaseを `tag_name` なしでPATCHすると、GitHubがTagを `untagged-…` に置き換え、公開時にその名前のTagを既定branchへ作ることがあります。Releaseの作成・公開・更新では常にTagを明示して送り、作成直後にTagが指定と違えば付け直し、それでも一致しなければ `release_tag_mismatch` を返します。
- `github_release_create` の再試行時に、draftを一覧から探して重複作成しないようにしました。`github_release_asset_upload` はdraftでも成果物追加後のReleaseをIDで取得し直します。
- `scripts\Build-Msi.ps1` がWiXの中間出力ディレクトリを削除し、増分ビルドを使わずにMSIを作るようにしました。これまでは以前のビルドで作られたMSI（古い版や古い内容）をそのまま出力することがありました。今回の実行で書かれていないMSIや、ProductName・ProductVersionが指定と違うMSIはエラーにします。
- この版のMSIは未署名です。起動時の自動更新では適用されないため、更新するにはMSIを手動で導入してください。
- 自動テストは全1,111件に合格しました。

## 2.2.4.1

- タスクトレイのメニュー先頭に、実行中のGithubieのバージョンを表示します。
- この版のMSIは未署名です。起動時の自動更新では適用されないため、更新するにはMSIを手動で導入してください。
- 自動テストは全1,095件に合格しました。

## 2.2.4.0

- 太い黒枠の白いHにGit風の丸と線を組み込んだアイコンを、タスクトレイ・実行ファイル・ダイアログ・インストール済みアプリ一覧へ適用します。
- 「Server → 状態／起動／終了」を追加します。HTTPサーバーの起動完了後は緑、OFF時はダークグレーのLEDを表示します。サーバー終了後もトレイから再起動でき、「Githubieを終了」でアプリ全体を終了できます。
- アプリ全体の再起動メニューを「トレイとMCPサーバーを再起動」に変更します。
- Windowsで起動状態ファイルの読み取りと置き換えが重なり、一時的にアクセス拒否になる場合に再試行します。
- 自動テストは、Windowsの起動状態ファイル置き換えに関する回帰テストを含め、全1,095件に合格しました。

## 2.2.3.0

- この版のMSIは未署名です。起動時の自動更新では適用されないため、更新するにはMSIを手動で導入してください。
- `github_repository_merge` で、明示したローカルbranch・remote追跡branch・tag・commitを、checkout中のbranchへpushせずにmergeできます。衝突時は作業ツリー・index・HEADを変更せずに中止して衝突path一覧を返し、全衝突pathの解消を明示した場合だけcommitします。

## 2.2.2.0

- この版のMSIは未署名です。起動時の自動更新では適用されないため、更新するにはMSIを手動で導入してください。
- `githubie repo relocate <repository> <local-root>` で、対話Desktop承認後に登録済みLocal Rootを変更できます。ジャンクションとシンボリックリンクは拒否します。
- Git AskPassがユーザーホストの保存済みTokenを読み取るようになり、ユーザーホスト経由のpushなど認証が必要なGit操作が動作します。
- Windowsへのサインイン時の自動起動で、コンソールウィンドウが表示されなくなりました。

## 2.2.1.0

- この版のMSIは未署名です。起動時の自動更新では適用されないため、更新するにはMSIを手動で導入してください。
- Windowsのタスクトレイに **バージョン情報…** を追加しました。製品名、概要、実行中のバージョン、発行元を確認できます。
- タスクトレイの **設定…** から、Windowsのサインイン時の起動と起動時の自動更新を切り替えられます。自動更新の適用には、Akatsukisoftの有効な署名が付いた新しい安定版MSIが必要です。
- 設定は実際のインストール先にある `config\githubie.json` に保存されます。実機で2.2.0.0から更新し、設定、ユーザープロフィール、登録済みリポジトリ、自動起動設定が保持されることを確認しました。

## 2.0 ユーザーホスト

2.0の導入・配置・CLI・MCP登録・自動起動・安全条件・削除/復旧は[ユーザーホスト正本](USER_HOST.ja.md)を使用してください。バイナリは `C:\Githubie`、可変データはユーザー別です。旧Service設定・Tokenを自動取り込みせず、Repositoryと認証を再登録します。`configure codex|claude` は秘密を含まないstdio接続を登録します。

## 1.x の参照・復旧資料

以下のService配置・直接Token入力・導入手順は1.x向けです。2.0では上記正本を優先してください。変更していない型付きMCP Toolの引数・結果schemaは2.0でも使用します。過去の受入記録は、その記載版の結果です。

本書はバージョニング方針とリリース手順を定めます（Buckettieの運用を踏襲）。

Version `1.8.13.2`は通常・選択差分commitを現在branchだけへ記録し、PR経路・push許可・保護設定から分離します。branch/SHA返却、branch/HEAD原子検証、専用indexによる保全、旧JSON互換を加え、push/merge/履歴操作の認可は維持します。ADR 0039を参照してください。この記述は候補版のもので、実機導入・Moyai実受入・公開Releaseは別の工程です。

## バージョニング方針

`Directory.Build.props`の`<Version>` / `<AssemblyVersion>` / `<FileVersion>` / `<InformationalVersion>`を4部構成`a.b.c.d`（各パート0以上の整数）の表示バージョン（Display Version）として一元管理します（AI_prompt共通バージョニングポリシーに準拠）。

| パート | 意味 |
| --- | --- |
| a（大機能） | 大機能を追加した場合に増加。大機能＝Phase単位で完成させる機能群（例: Phase 1コア実装一式） |
| b（中機能） | 中機能を追加した場合に増加。大機能を構成するサブ機能（例: Phase 2の個別MCP Tool追加） |
| c（小機能） | 小機能を追加した場合に増加。中機能を構成するサブ機能 |
| d（修正・軽微） | バグ修正・軽微な機能追加で増加 |

上位パートが増えたら下位パートは0にリセットします。カテゴリの判断がつかない場合は、増加させる前にユーザーへ確認します。

Windows Installerの`ProductVersion`はMSI仕様上3部構成（`MAJOR.MINOR.BUILD`、各255以下）までしか比較に使わないため、Display Versionの先頭3部をそのまま用います（例: Display Version `1.0.0.0` → Product Version `1.0.0`）。修正番号だけの更新でも既存版を置換できるよう、同一3部版のMajor Upgradeを許可します。

Display Version `1.8.11.0`は未公開ですが、2026-10-15に`C:\Githubie`へ実機Upgrade導入済みです。

Version `1.8.11.0`では、Repository単位のPull Request許可経路を追加しました。`pull_request_routes`で経路の読取・承認付き更新ができ、`github_pr_create`でsource/destinationを指定できます。未指定時は各Repositoryの従来のDevelopBranch→MainBranchを維持します。許可外経路はGitHub API呼出し前に拒否します。Repository設定の読取・部分更新機能も含みます。全577テスト成功、WiX MSIは警告0・エラー0で作成済みです。MSI: `.local/installer/output/Githubie-1.8.11.0-win-x64.msi`、SHA-256 `EE934F2B3A1A4987C6E4C1197F95903224FA2D975172F69EA43B5069480B9304`。2026-10-15に同MSIを`C:\Githubie`へUpgrade導入し、Windows ServiceがRunning、MCP稼働版が1.8.11.0であることを確認しました。GitHub Release・commit・pushは未実施です。

Version `1.8.10.0`では、パス指定に対応したstash作成・一覧・適用・削除をMCPと汎用CLI呼び出しへ追加しました（ADR 0034）。作成はuntracked fileを含み、Repository相対pathsの省略時は全変更を対象にします。適用はindexを復元し、適用・削除には完全なstash object IDを指定します。既存のAllowlist、Assertion Scope、監査経路を使用します。

Version `1.8.9.9`では、Moyai Repository Provider Contractに合わせてGitリモートURLのowner/repoパスの大文字小文字を維持し、ホスト名は区別せず照合します（ADR 0032）。修正はdevelop `a9d1486`にcommit済みで、自動テスト513件が全件成功しました。2026-10-01に管理者セッションから`C:\Githubie`へ導入し（`--moyai --direct-unrestricted`を維持）、main `10ded57`（PR #42）からMoyai経由でGitHub Release `v1.8.9.9`として公開し、MSI、ZIP、各SHA-256ファイルを添付しました。MSIのSHA-256は`8314EA587698B1E575FC6173ABE648F65FE5ABA62F61AA7BC300735EF5E0CE09`です。

Version `1.8.9.8`では、Moyai Repository Provider Contractの「Gitリモートの解決」に対応しました（ADR 0032）。Remoteと通信するGit操作は任意引数`remote`を受け付け、引数、登録名、登録RepositoryとURLが一致する唯一のHTTPSのRemote（複数あれば`github-origin-https`）の順にRemoteを決めます。名前で指定したRemoteは退避せずに検証し、失敗時は`provider_remote_not_found`、`provider_remote_ambiguous`、`provider_remote_mismatch`を返します（SSHは`error.provider.code`に`remote_https_required`を残します）。`github_provider_capabilities`は`remote_resolution`（version 1、mode `repository_url`）を返します。自動テスト510件が全件成功しました。実機では、`C:\Githubie`へのUpgradeで`--moyai --direct-unrestricted`が引き継がれ、capabilitiesが`remote_resolution`を返し、登録済み`origin`および`remote=origin`でstatusとfetchが成功し、`remote=no-such-remote`が`provider_remote_not_found`になることを確認しました。MSIのSHA-256は`8F4C60D1DA39957D99A4D585B525154F1FD7DE77CA03028E2D4B79D2215996A3`です。2026-09-28に、main `d97d6a5`（PR #40）からMoyai経由でGitHub Release `v1.8.9.8`として公開し、MSI、ZIP、各SHA-256ファイルを添付しました。その後、`direct_connection: unrestricted`のもとで、`Authorization`を持たないネイティブMCPクライアントから、この記録を`develop`へ直接commit・pushできることを確認しました。

Version `1.8.9.7`では、Moyai Consumer Contractの`direct_connection`に対応しました。`--moyai`だけではHeaderなしのloopback直接接続に`repository.read`のToolだけを許可し、`--moyai --direct-unrestricted`（MSI `DIRECT_UNRESTRICTED=1`、引き継ぎあり）ではすべてのRepository Toolを許可します。`github_provider_capabilities`は`authentication.integration_mode`と`authentication.direct_connection`を返します。Moyai Project UUIDのないRepository（`github_repository_create`で作成したものなど）があっても、Moyai連携モードのサービスが起動しなくなることはなくなり、そのRepositoryへのMoyai要求は拒否して警告をログへ記録します。起動失敗時の構成エラーは`service-state.json`へ残します。自動テスト491件が全件成功しました。実機では、初回のインストールが対応付けのない`kotodamaspecguard`により失敗してロールバックしました。修正後、`C:\Githubie`へのインストールで`--moyai --direct-unrestricted`が登録され、`integration_mode=moyai, direct_connection=unrestricted`で起動し、capabilitiesが同じ値を返し、直接の`github_fetch`が成功し、不正なAssertionが401になることを確認しました。MSIのSHA-256は`5CA0AC3F183AFCD202592C1417197A6DE1583832D39B64B6812A490BF09F9B7B`です。

Version `1.8.9.6`では、対話承認付きでGitHub Repositoryを新規作成する`github_repository_create`を追加しました（ADR 0031）。`local_root`を指定すると、未設定の`origin`へ作成先を設定し、承認とToken入力を繰り返さずに登録まで行います。自動テスト478件が全件成功しました。`C:\Githubie`へのUpgrade（連携モード`--moyai`の引き継ぎ）と、実機での作成を検証しました。権限のないTokenでは`permission_denied`とGitHubの拒否理由が返り、Repositoryもoriginも作られず、保存したTokenが削除されることを確認しました。作成権限のあるTokenでは、private Repository `katsushoe/KotodamaSpecGuard`の作成、`origin`の設定、`kotodamaspecguard`としての登録が成功しました。MSIのSHA-256は`435F1E4F52B40A4001C9241F761C0D59FDF9D39CB670A3DF3353B154D547FD65`です。

Version `1.8.9.5`では、GitHub REST APIが失敗したとき、GitHubのHTTP statusと応答本文の`message`（あれば`documentation_url`）を`error.diagnostic`として返し、同じcorrelation IDで監査ログへ記録します。Tokenは含めず、500文字までに制限します。mergeableと判定されたPull Requestのmergeが405で拒否された場合は、再試行不要の`pull_request_merge_rejected`を返します。自動テスト451件が全件成功しました。`C:\Githubie`へのUpgrade（連携モード`--moyai`の引き継ぎ）、MCP版1.8.9.5、存在しないPull Requestの取得で`diagnostic`とcorrelation IDの一致する監査記録が得られること、ログにTokenが含まれないことをWindows実機で検証しました。MSIのSHA-256は`1084CBAF07B70A82E8C2806CDFDCEB1E4364FC50B1A649B7260E58A5A6AD83C2`、ZIPは`3706670E0D7CFD2B1C401DBC73D927E9860BAC12AFCF5FF7E338AC0D60A71A80`です。

Version `1.8.9.4`では、Repository登録単位でCommit作成者名とメールアドレスを保持し、`github_repository_commit`のGit実行時に明示します。旧登録では有効なRepositoryローカル設定を使用し、どちらにも作成者がない場合はStage前に`author_identity_missing`を返します。自動テスト441件が全件成功し、MSI／ZIPとSHA-256をローカル作成しました。`C:\Githubie`でのMSIアップグレード、導入版、サービス自動起動、設定検査、設定とデータの保持を検証済みです。公開は未実施です。

Version `1.8.9.3`では、次の変更を行いました。

- Moyai Provider Assertion（ES256）の検証を`--moyai`付きで起動した連携モードに限定し、既定は単体動作モードとした。MSIでは`MOYAI=1`で連携モードを選び、その選択をUpgrade後も引き継ぐ。
- Token入力GUIの5分タイムアウトを廃止し、入力完了、キャンセル、または画面Processの終了まで待機するようにした。
- MSI／ZIPのPublishをProjectごとに分け、`System.Text.Json`などServerが要求するAssembly Versionを検査するようにした。

自動テスト433件が全件成功しました。MSI／ZIPのBuildとSHA-256、`C:\Githubie`への単体動作モードでのUpgrade、Install済みVersion、Service起動、設定検査、直接のRepository ToolをWindows実機で検証しました。

Version `1.8.8.3`では、remote Tag置換後に対象のlocal Tag refを強制同期し、古いlocal Tagによるnon-fast-forward誤判定を防止します。自動テスト371件が全件成功し、`C:\Githubie`へのMSI Upgradeを実機検証しました。

Version `1.8.8.1`では、`github_tag_create`がRemote Annotated Tagと同一のTag objectを同じ登録RepositoryのLocal Tag refへ永続化します。永続化失敗時は成功を返さず、同一Remote Tagへの`github_tag_push`は冪等に成功します。

Version `1.8.8.1`では、自動テスト366件の全件成功、MSI BuildとSHA-256、`C:\Githubie`へのUpgrade Install、Install済みVersion、Windows Service自動起動、設定検査、登録済み9 Projectの保持をWindows実機で検証しました。

Version `1.8.8.0`では、Moyai互換のGitHub Release作成・取得・公開・取下げライフサイクルを追加しました。Versionは`v{version}`へ写像し、取下げ時はReleaseのみ削除してTagを保持します。自動テスト361件が全件成功しました。

## Gitタグ

リリース時は`v<Display Version>`形式のTagをmainへ作成します（例: `v1.0.0.0`）。Tag対象はmain HEADのみとします（[docs/adr/](docs/adr/)の設計判断と同じ原則）。

## リリース手順

1. `Directory.Build.props`のVersion 4項目を更新する（カテゴリ判断が不明な場合はユーザーに確認する）
2. `dotnet build Githubie.slnx` / `dotnet test Githubie.slnx`が0警告・0エラー・全件成功であることを確認する
3. MSIとZIPをビルドする

   ```powershell
   pwsh scripts\Build-Msi.ps1 -DisplayVersion <version> -ProductVersion <3-part-version>
   pwsh scripts\Build-Zip.ps1 -DisplayVersion <version>
   ```

4. 生成された`.msi` / `.zip`とそれぞれの`.sha256`を確認する（[PACKAGES.md](PACKAGES.md)のパッケージ契約に一致すること）
5. MSIの実インストール・アップグレード・アンインストールを実機または管理者権限で検証する
6. mainへコミットし、`v<version>`Tagを作成する
7. GitHub Releaseを作成し、MSI・ZIP・SHA-256を添付する。リリースノートには変更点・検証結果（`dotnet test`件数、MSI/ZIPビルド結果）を記載する

## 検証項目

- 自動テスト: 全件成功（件数を記録）
- MSIリリースビルド: 0警告・0エラー
- MSI/ZIP: バージョン、SHA-256、標準ディレクトリ構成、ドキュメント同梱を確認
- MSI Install／Upgrade／Uninstallの実機または管理者権限での検証
- 設定・DPAPI Token・監査ログ等の環境依存データが成果物に含まれていないことを確認

## 検証履歴

Version `1.0.0.0`では、Phase 1のコア実装、Windows実機での読み取り・書き込み疎通、Windows Service運用、当時の自動テスト114件、MSI Install／Upgrade／Uninstallを検証しました。実機検証で判明したMSI作成ディレクトリのACL不備（`auth set`が`IoError`になる問題）は修正済みです（[ADR 0013](docs/adr/0013-msi-directory-acl-grants.md)）。

Version `1.6.0.4`では、自動テスト285件の全件成功、`C:\Githubie`へのMSI Install／Upgrade、既存設定とRepository Dataの保持、Windows Service起動、MCP応答、大文字小文字を区別しない認証済みRepository検索をWindows実機で検証しました。

Version `1.6.0.5`では、明示的なLocal Tag pushの診断を原因別にし、既存Remote Tagが同一か競合かを判定して競合Tagの上書きを拒否します。また、`github_tag_create`がLocal Tagを作成せずRemote Annotated Tagを公開する操作であることを明確化しました。

Version `1.6.0.5`では、自動テスト291件の全件成功、MSI／Portable ZIPのBuildとSHA-256、`C:\Githubie`へのMSI Upgrade、Install済みファイルのVersion、既存設定とRepository Dataの保持、Windows Service起動、CLI設定検査、MCP応答をWindows実機で検証しました。

Version `1.6.0.6`では、Policyに従うRepository working tree diff／local commit操作を追加し、標準response/error contract、監査ログ、Provider Capabilityへ反映しました。自動テスト292件の全件成功、MSI BuildとSHA-256、`C:\Githubie`へのMSI Upgrade、Install済みVersion、既存設定とRepository Dataの保持、Windows Service起動、CLI設定検査、新ToolのMCP SchemaをWindows実機で検証しました。

Version `1.7.0.0`では、`list_projects`、push前の候補確認指示、未登録push時の候補提示を追加しました。自動テスト294件の全件成功、MSI BuildとSHA-256、`C:\Githubie`へのMSI Upgrade、Install済みVersion、既存設定とRepository Dataの保持、Windows Service起動、CLI設定検査、`list_projects`応答、未登録pushの`error.candidates`をWindows実機で検証しました。

Version `1.8.0.0`では、Repository登録承認後の最前面画面による任意Token設定を追加し、Token入力のスキップまたは保存失敗時もRepository登録を維持します。

Version `1.8.0.0`では、自動テスト296件の全件成功、MSI BuildとSHA-256、`C:\Githubie`へのMSI Upgrade、Install済みVersion、既存設定とRepository Dataの保持、Windows Service起動、CLI設定検査、MCP応答、Repository登録結果の`token_configured`／`token_status` SchemaをWindows実機で検証しました。

Version `1.8.1.0`では、CLIの`tools/call`を11分待機へ延長し、疎通確認とTool一覧の5秒待機を維持することで、承認画面とToken入力画面がClient Cancellationで閉じる問題を修正しました。自動テスト299件の全件成功、MSI BuildとSHA-256、`C:\Githubie`へのUpgrade、Install済みVersion、Windows Service自動起動、CLI設定検査、MCP Version応答、登録済みProjectの保持をWindows実機で検証しました。

Version `1.8.3.0`では、単独の`githubie auth set`からToken画面を開く場合も、登録済みRepository URLを解決して表示します。自動テスト301件の全件成功、MSI／Portable ZIPのBuildとSHA-256、`C:\Githubie`へのInstall、Install済みVersion、Windows Service自動起動、CLI設定検査、登録済みProjectの保持をWindows実機で検証しました。

Version `1.8.3.1`では、実PATによるHTTPS pull／tag push経路、自動テスト301件の全件成功、MSI BuildとSHA-256、`C:\Githubie`への同一3部版Upgrade、Install済みVersionとMCP Version、Windows Service自動起動、CLI設定検査、登録済み9 Projectの保持、手動Uninstall／ReinstallをWindows実機で検証しました。手動UninstallでServiceとProcessが消去され、設定・Database・Secret Directoryが保持されること、ReinstallでServiceが再作成・起動することを確認しました。

Version `1.8.3.2`では、MSIによるService消去ライフサイクルの確認結果と、WiX ServiceControlの変更が不要という結論を反映します。自動テスト301件の全件成功、MSI BuildとSHA-256、`C:\Githubie`への同一3部版Upgrade、Install済みVersionとMCP Version、Windows Service自動起動、CLI設定検査、登録済み9 Projectの保持をWindows実機で検証しました。

Version `1.8.4.0`では、GitHub Issue一覧・詳細の読み取り操作をMCPとCLIへ追加します。自動テスト305件の全件成功、MSI BuildとSHA-256、`C:\Githubie`へのUpgrade、Install済みVersionとMCP Version、Windows Service自動起動、設定検査、登録済み9 Projectの保持、Issue Tool 2件の公開をWindows実機で検証しました。

Version `1.8.5.0`では、初回Commit前のRepository状態取得と初回Local Commitに対応します。自動テスト307件の全件成功、MSI BuildとSHA-256、`C:\Githubie`へのUpgrade、Install済みVersionとMCP Version、Windows Service自動起動、設定検査、登録済み9 Projectの保持、unborn branchの状態出力をWindows実機で検証しました。
