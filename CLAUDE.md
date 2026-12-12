# silksong-fishing

《丝之歌》（1.1.33339，Unity Mono）的 BepInEx 5 插件：自动钓鱼 + 全鱼图鉴（图鉴未开始）。

## 构建
- `pwsh -File build.ps1`：编译到 `bin/` 并核对所有成员引用在当前游戏版本里存在。
- `pwsh -File build.ps1 -Install`：再复制到游戏的 `BepInEx\plugins\SilksongFishing`。插件只在游戏启动时加载，装完要重启游戏。
- 编译器是系统自带的 csc，**只支持 C# 5**：没有 `?.`、`$""`、ref 返回；私有字段用 `AccessTools.Field`。
- 没有自动化测试。实际效果只能进游戏看，日志在 `BepInEx\LogOutput.log`，搜 `Silksong Fishing`。

## 结构
- `src/VirtualInput.cs`：补丁 `OneAxisInputControl.Commit`，在按键提交前补上"按下"。
- `src/AutoFisher.cs`：读主角 `toolEventTarget` 状态机和鱼饵 `Control` 状态机的当前状态，决定按什么。不改概率和时限。
- `data/fish_db.json`：60 种鱼的地点、概率、鱼饵、难度和护符加成，由 `tools/export.py` 从游戏本体生成。
- `tools/`：资源解析脚本。依赖它们自己旁边的 `out/`、`lang/`、`save/`（不入库），重新跑之前要先重新导出。

## 钓鱼机制（来自游戏文件）
- 提竿时限：简单 2 秒 / 普通 1 秒 / 困难 0.65 秒；对上吸引护符 ×1.5。
- 连打时限：2 / 1 / 0.8 秒；负重环带 ×1.5。两次按键短于 0.15 秒会被忽略。次数 4–5 / 6–8 / 9–10。
- 护符不改变会上钩的鱼种，只影响等待时间和按键时限。
- 鱼饵离岸 4 格内，杂物权重 ×10。抛竿每次耗 1 格灵丝。
- 普通水池有剩余鱼量，钓空后坐长椅重置；海面不减。

## 界面
图鉴要用游戏自带的立绘、图标、字体和官方文本，不另画素材；名称和描述在运行时从游戏读取。
