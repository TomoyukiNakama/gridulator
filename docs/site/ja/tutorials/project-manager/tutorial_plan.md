# チュートリアルメモ


# 要件


## 技術要件
- sqlite
- dapper
- c# / gridulator (NuGet: Gridulator.WinForms, プレビュー版)
  - https://github.com/TomoyukiNakama/gridulator
- winforms
  

# 画面
- ログイン
- ユーザー一覧
- ユーザー作成/編集
- プロジェクト作成
- プロジェクト一覧
- タスク一覧
- タスク作成/編集


## ログイン

### ui項目
- ログイン入力項目
- ログイン


### ログイン入力項目
- eメール
- パスワード


### users table
- id
- name
- email
- hashed_password (平文のパスワードは保存しない)


## ユーザー一覧

### ui項目

- ユーザー一覧検索項目
- 新規作成ボタン
- ユーザー一覧グリッド


### ユーザー一覧検索項目

- id
- name
- email


### グリッドへの出力項目
- id
- name
- email
- 詳細
  - ユーザー編集画面を参照 


## プロジェクト一覧

### ui項目
- プロジェクト一覧検索項目
- 検索ボタン
- 新規作成ボタン
- プロジェクト一覧グリッド


### projects table

- id
- title
- start_date
- end_date
- status


### project_members table

- project_id (projects.id)
- user_id (users.id)

ユーザー名は users と JOIN して取得する


### プロジェクト一覧検索項目

- projects.id
- projects.title
- projects.start_date
- projects.end_date
- projects.status


### プロジェクト一覧グリッドへの出力項目

- projects.id
- projects.title
- projects.start_date
- projects.end_date
- projects.status
- 詳細
  - プロジェクト編集画面へ
- タスク
  - タスク一覧画面へ


## プロジェクト編集画面

- projects.id (do not edit this field)
- projects.title
- projects.start_date
- projects.end_date
- projects.status
- 更新ボタン(show only edit mode)
- 新規作成ボタン(show only create mode)


## タスク一覧画面

### tasks table

- id
- project_id (projects.id)
- task_no
- title
- file_path
- start_date
- end_date
- status


### subtasks table

- id
- task_id (tasks.id)
- subtask_no
- title
- file_path
- start_date
- end_date
- status


### template_tasks table

- id
- title
- necessary_hours (必要工数)
- template_file_path


### template_subtasks table

- id
- template_task_id (template_tasks.id)
- title
- necessary_hours (必要工数)
- template_file_path


### タスク一覧UI項目

- タスクテンプレート読み込みボタン
  - テンプレートタスク
- タスク一覧グリッド


### タスク一覧検索項目

- projects.title
- projects.start_date
- projects.end_date
- tasks.title
- tasks.start_date
- tasks.end_date
- 検索ボタン


### タスク一覧グリッド

- projects.title
- projects.start_date
- projects.end_date
- tasks.title
- tasks.start_date
- tasks.end_date


# グリッドの構成

- 親タスク
  - tasks.id, title, task_no, start_date, end_date, status, file_path
- 子タスク
  - subtasks.id, title, subtask_no, start_date, end_date, status, file_path

グリッドは、親タスク-子タスクのツリーで表示する

- Gridulator の `DataTree` を使う (`DataTreeChildField = "Children"`)
- テーブルは tasks と subtasks に分け、読み込み後に C# 側で親子に組み立てる
- 子がない親タスクの `Children` は null にする (空のリストだと開閉ボタンが出る)
- 保存時は親の行か子の行かを見て、tasks / subtasks に振り分ける
- tasks.id と subtasks.id は重複しうるので、id だけで行を識別しない
- 検索は SQL 側で行う (グリッドの絞り込みでは、親が条件に合わないと子も隠れる)

子タスクのステータスを完了にしないと親タスクが終了しない
最後の子タスクを終了したら、親タスクを終了するか確認する


# 画面の構成

[screen_layout.md](screen_layout.md) を参照


# 未決事項

- ユーザー作成/編集画面、タスク作成/編集画面の項目
- プロジェクトメンバーを割り当てる画面
- status の値
- テンプレート読み込み時の start_date / end_date の決め方
- 既存の「作業管理」チュートリアルとの関係 (続編とする案)
- Windows での動作確認の方法
