# Silksong Fishing

《空洞骑士：丝之歌》DLC《悲恸之海》的钓鱼插件：**自动钓鱼**，加一本游戏内的**全鱼图鉴**。

> A BepInEx 5 plugin for *Hollow Knight: Silksong* (Sea of Sorrow DLC): auto-fishing (F7) and an in-game atlas of all 60 fish (F8) showing where to catch them, odds, lures and charm effects. The plugin's own text is in Chinese only.

<p align="center"><img src="docs/atlas.png" alt="图鉴界面：左侧是鱼的图标，右侧是选中鱼的描述、鱼饵、难度和出没地点" width="700"></p>

## 功能

### 自动钓鱼（F7）

自动抛竿、等待、提竿、连续拉扯，钓上来后走过去捡起，再回到原位继续。

- 它只是替你按键，不修改上钩概率和按键时限，难钓的鱼仍有可能跑掉。
- 移动、跳跃或冲刺会立刻停止，把操作交还给你。

### 鱼图鉴（F8）

界面用的是游戏自带的收藏展板，字体、花纹、图标和音效都与原版一致，支持手柄。

- **此地可钓**：当前场景能钓到的鱼，没收集的排在前面。
- **普通饵 / 熔岩饵 / 蓝血饵**：60 种鱼按鱼饵分组，标题显示收集进度，没钓到的图标会压暗。
- **钓鱼护符**：哪些护符影响钓鱼、效果是什么、吸引或排斥哪些鱼。
- 每种鱼都写明去哪钓、每处的概率、所需鱼饵、难度和相关护符。

## 安装

需要 Windows 版游戏（在 1.1.33339 上开发）和 [BepInEx 5](https://github.com/BepInEx/BepInEx/releases)（x64，在 5.4.23.2 上开发）。

1. 把 BepInEx 解压到游戏根目录，启动一次游戏再退出。
2. 到 [Releases](https://github.com/Ayin-cc/silksong-fishing/releases) 下载 `SilksongFishing-版本号.zip`，解压到游戏根目录（有 `Hollow Knight Silksong.exe` 的文件夹）。DLL 会落在 `BepInEx\plugins\SilksongFishing\` 里。
3. 启动游戏。

卸载时删除 `BepInEx\plugins\SilksongFishing` 文件夹即可。插件不直接改写存档；钓到的鱼由游戏照常保存。

## 使用

| 按键 | 作用 | 条件 |
|---|---|---|
| F7 | 开始或停止自动钓鱼 | 装备投线器，站在水边并面向水面 |
| F8 | 打开或关闭图鉴 | 站稳，且没有坐在长椅上 |

- 图鉴里用方向键选择，按 F8、Esc 或取消键关闭。
- **看图鉴时游戏不会暂停**，受到攻击会自动关闭。
- 每次启动游戏后，第一次打开图鉴需要稍等片刻，游戏要载入展板。

## 设置

首次运行后生成 `BepInEx\config\local.SilksongFishing.cfg`，修改后重启游戏生效。

| 分类 | 选项 | 默认 | 说明 |
|---|---|---|---|
| 自动钓鱼 | 开关键 | `F7` | |
| 自动钓鱼 | 抛竿距离 | `Auto` | 先抛最远，落不进水里再改近；也可固定为 `Near` / `Middle` / `Far` |
| 自动钓鱼 | 自动捡鱼 | `true` | 关闭后只负责钓上来 |
| 图鉴 | 打开键 | `F8` | |
| 图鉴 | 保存截图 | `false` | 调试用，把图鉴画面存到插件文件夹的 `atlas.png` |

## 钓鱼小知识

以下来自对游戏文件的分析：

- 60 种鱼里，8 种只能用熔岩饵钓，5 种需要蓝血饵。
- 鱼饵离岸 4 格以内时，钓到杂物的权重是平时的 10 倍，所以尽量抛远。
- 护符不改变会上钩的鱼种，只影响等待时间和按键时限。
- 普通水池的鱼会钓空，坐长椅后恢复；海面不会。

## 已知限制

- 游戏更新后，插件可能需要重新编译或修改才能使用。
- 地区和岛屿用游戏的官方中文名；“上层”“左侧”这类方位是根据游戏内部命名写的，个别可能不够准确。

## 编译

需要 Windows、PowerShell 7，以及装好 BepInEx 的游戏。编译器用系统自带的 C# 编译器，不用另装。

```powershell
pwsh -File build.ps1 -Game "D:\SteamLibrary\steamapps\common\Hollow Knight Silksong" -Install
```

去掉 `-Install` 则只编译到 `bin\`。编译后会自动核对插件用到的游戏成员在当前版本里是否都存在。

| 目录 | 内容 |
|---|---|
| `src/` | 插件源码 |
| `data/` | 鱼的地点、概率、鱼饵和护符数据 |
| `tools/` | 从游戏文件整理数据用的脚本，编译插件时不需要 |

## 声明

非官方的玩家作品，与 Team Cherry 无关。插件和仓库不附带游戏的图片、音频或程序文件，图标、名称和描述都在运行时从你自己的游戏里读取；上面的界面截图取自游戏画面，其中的美术版权归 Team Cherry 所有。
