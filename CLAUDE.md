# silksong-fishing

《丝之歌》（1.1.33339，Unity Mono）的 BepInEx 5 插件：自动钓鱼（F7）+ 全鱼图鉴（F8）。

## 构建
- `pwsh -File build.ps1`：编译到 `bin/` 并核对所有成员引用、以及 `AccessTools` 按名字取的私有成员，在当前游戏版本里都存在。
- `pwsh -File build.ps1 -Install`：再复制到游戏的 `BepInEx\plugins\SilksongFishing`。插件只在游戏启动时加载，装完要重启游戏；游戏开着也能装（旧 DLL 改名为 `.old`）。
- 编译器是系统自带的 csc，**只支持 C# 5**：没有 `?.`、`$""`、ref 返回；私有字段用 `AccessTools.Field`。
- 游戏不在默认位置时加 `-Game <目录>`。
- 没有自动化测试。实际效果只能进游戏看，日志在 `BepInEx\LogOutput.log`，搜 `Silksong Fishing`。

## 结构
- `src/VirtualInput.cs`：补丁 `OneAxisInputControl.Commit`，在按键提交前补上"按下"。
- `src/AutoFisher.cs`：读主角 `toolEventTarget` 状态机和鱼饵 `Control` 状态机的当前状态，决定按什么。不改概率和时限。
- `data/fish_db.json`：60 种鱼的地点、概率、鱼饵、难度和护符加成，由 `tools/export.py` 从游戏本体生成。
- `src/FishAtlas.cs`：图鉴的打开、关闭、分区和版面。`AtlasEntries.cs` 是每一格的内容，`AtlasData.cs` 读内嵌的地点表。
- `data/atlas.tsv`：中文地点和各场景概率，内嵌进 DLL；由 `tools/atlas.py` 从 `fish_db.json` 生成，地名对照表也在里面。
- `tools/load.ps1`：在游戏外检查 DLL 的类型能否加载、内嵌数据是否完整。
- `tools/`：资源解析脚本。依赖它们自己旁边的 `out/`、`lang/`、`save/`（不入库），重新跑之前要先重新导出。

## 钓鱼机制（来自游戏文件）
- 提竿时限：简单 2 秒 / 普通 1 秒 / 困难 0.65 秒；对上吸引护符 ×1.5。
- 连打时限：2 / 1 / 0.8 秒；负重环带 ×1.5。两次按键短于 0.15 秒会被忽略。次数 4–5 / 6–8 / 9–10。
- 护符不改变会上钩的鱼种，只影响等待时间和按键时限。
- 鱼饵离岸 4 格内，杂物权重 ×10。抛竿每次耗 1 格灵丝。
- 普通水池有剩余鱼量，钓空后坐长椅重置；海面不减。

## 图鉴界面
- 用游戏自己的收藏展板 `CollectionViewBoard`，不另画素材；名称、描述、图标在运行时从游戏读取。
- 展板没有独立预制体。第一次打开时附加加载 `Scenes/Belltown_Room_Spare`，在其他物体的 `Start` 之前停用它们，取出展板后卸载场景；卸载会释放**两次**引用，归零后动画和图集被强制销毁、整块展板全透明，所以要多持几份场景句柄。
- 看图鉴时游戏**不暂停**。不要用 `GameManager.SetIsInventoryOpen`：它把 `timeScale` 设为 0，而展板的开合用 `WaitForSeconds`，会永远关不掉。用 `HeroController.AddInputBlocker` 加 `PlayerData.disablePause`。
- 新增界面文字前，确认字在 `perpetua_tmpro` 或 `chinese_body` 字库里（`tools/font.ps1`），不要用 →★●◆ 这类符号。
- 配置"图鉴 / 保存截图"打开后，每次打开图鉴都会把画面存到插件目录的 `atlas.png`，用来检查版面。
