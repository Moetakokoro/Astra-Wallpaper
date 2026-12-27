<p align="center"><img src="docs/banner.png" width="100%" alt="Astra Wallpaper · 星と響きの物語 · 萌田ひびき &amp; Astra"></p>

<p align="center"><strong>给 Codex 的聊天窗口换一片星空。</strong><br>
Astra Wallpaper 是一款非官方 Windows 桌面工具。你也可以关掉壁纸，只在标题栏查看剩余额度。</p>

<p align="center"><a href="https://github.com/Moetakokoro/Astra-Wallpaper/releases"><strong>↓ 下载 Windows x64 便携包</strong></a>　·　<a href="#第一次启动">第一次启动</a>　·　<a href="GUIDE.md">使用指南</a>　·　<a href="DEVELOPMENT.md">从源码构建</a></p>

<p align="center"><img src="docs/night.png" width="43%" alt="深色星空面板，预览《星光的回响》">　<img src="docs/day.png" width="43%" alt="浅色晨曦面板，壁纸可见度调至 72%"></p>

## 从夜空到晨曦

点面板右上角的太阳或月亮就能切换日夜主题，Codex 自己的配色保持不变。

- **换张壁纸**　从 [Astra Select](#-astra-select) 的五张内置壁纸里挑一张，或导入自己的 PNG、JPG。背景太抢眼时，可以单独调低聊天区透明度。
- **看一眼额度**　标题栏显示 5 小时和每周剩余额度。把鼠标停在星星上，就能看到重置时间和重置卡信息。[了解上下文占用](GUIDE.md#查看剩余额度)
- **暂时收起星空**　右键点击托盘里的三星图标，选择「恢复默认背景」。下次启用时，选图和透明度设置都会保留。

## 第一次启动

在 [Releases](https://github.com/Moetakokoro/Astra-Wallpaper/releases) 中选择 `AstraWallpaper-v1.3-Windows-x64.zip`。源码压缩包不含启动器和 Node.js。

请先安装兼容的 Windows 桌面版 Codex（`OpenAI.Codex` 应用包）。AW 需要 Windows PowerShell 和 .NET Framework 4.8，已内置 Node.js。

**Windows 首次启动提示**

Astra Wallpaper 的启动器尚未签名。首次运行时，Microsoft Defender SmartScreen 可能会提示「Windows 已保护你的电脑」。

请从[本项目的 GitHub Releases](https://github.com/Moetakokoro/Astra-Wallpaper/releases) 下载便携包，在下载目录打开 PowerShell，执行 `Get-FileHash .\AstraWallpaper-v1.3-Windows-x64.zip`，将结果与同一版本附件 `SHA256SUMS.txt` 中的值比对。点击「更多信息」，确认应用名称为 `AstraWallpaper.exe`。只有在校验一致且信任文件来源时，才考虑选择「仍要运行」。如果校验不一致，请勿运行。无需关闭系统安全防护。

> **仅在可信电脑上使用。** AW 会为 Codex 开启本机调试端口，其他本机程序可能通过它访问已登录的页面。**单独退出 AW 不会关闭端口。** 处理敏感任务前，请彻底退出 ChatGPT / Codex，再从官方入口启动。

1. 将压缩包**完整解压**到你可以写入的文件夹，保留程序和子文件夹在一起。
2. 保存手头的工作。如果 ChatGPT / Codex 已经打开，请从应用菜单或系统托盘彻底退出。只关窗口可能仍会在后台运行。
3. 双击 `AstraWallpaper.exe`，AW 会自动启动 Codex。以后想用壁纸时，也从这里启动。
4. 点击任务栏右下角的**三星图标**打开控制面板。找不到图标时，展开隐藏图标列表，或再次双击 `AstraWallpaper.exe`。

第一次打开，迎接你的是《星光的回响》和深色星空面板。壁纸可见度、聊天区透明度均为 100%，壁纸与剩余额度显示默认开启。

> ✦ **推荐在 Codex 中开启深色模式。** 搭配《星光的回响》，夜空更深邃，湖面的点点灯火更醒目，白色文字也更容易读清。
>
> 在 Codex 窗口按 `Ctrl` + `,`（逗号）打开设置，进入「外观」→「主题」，选择「深色」。AW 面板右上角的日夜切换只改变面板本身的外观。

如果你创建了桌面快捷方式，可以在快捷方式的「属性 → 更改图标」里选用 `assets\icons\Astra-Orion.ico`，让三颗星避开左下角的小箭头。

## ✦ Astra Select

选择「更换壁纸」，打开 `wallpapers\Astra Select` 文件夹，就能找到这五张壁纸。点击下表中的画名也可以查看原图。

| 内置壁纸 | 创作者 | 来源 |
| --- | --- | --- |
| [星光的回响 · Echoes of Starlight](<wallpapers/Astra Select/Echoes of Starlight.png>) | 萌田ひびき & Astra Twinkle | AW 二创壁纸 · [角色出处](#小龙娘的形象与鸣谢) |
| [星河入湖 · Starfall](<wallpapers/Astra Select/Starfall.jpg>) | Andrew Coelho | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File%3AMilky_Way_Lake_Mountains_%28Unsplash%29.jpg) |
| [暮色余晖 · Afterglow](<wallpapers/Astra Select/Afterglow.jpg>) | Ruston Youngblood | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File%3AOpen_Water_During_Sunset_%28Unsplash%29.jpg) |
| [林间光束 · Sunbeam](<wallpapers/Astra Select/Sunbeam.jpg>) | Filip Varga | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File%3ASun%27s_rays_in_a_dense_forest_%28Unsplash%29.jpg) |
| [山间静水 · Stillwater](<wallpapers/Astra Select/Stillwater.jpg>) | Paul Summers | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File%3AStill_waters_by_the_mountains_%28Unsplash%29.jpg) |

四张风景摄影的来源页均标注 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)。表中的中英文名称是本合集使用的标题。

## 小龙娘的形象与鸣谢

感谢 [ZipZipPipe](https://space.bilibili.com/4168597) 创作并分享 GPT 龙娘。Astra Twinkle 的形象参考了[《大AI和小AI们》](https://www.bilibili.com/video/BV1tE9XBbErS/)中的白发龙娘，星空服饰参考了作者发布的[《GPT-6 Astra》](https://www.bilibili.com/opus/1244428286878023718)。

我们借助 AI 为她设计了指尖托起小星星的姿势和露出小虎牙的笑容，并为 Astra Wallpaper 制作了面板立绘、头像图标和壁纸《星光的回响》。感谢作者在[《“亿万”身家的她们》](https://www.bilibili.com/video/BV1bARXBYEZz/)的简介中表达对再创作的支持。

以上角色美术用于本项目的非商业二次创作，不随程序代码一并授权。如需另行使用或分发，请核实相关权利人的许可范围。

## 程序许可与致谢

© 2026 萌田ひびき。Astra Wallpaper 自有程序代码采用 [MIT 许可证](LICENSE)。你可以使用、修改、分发和商用这些代码，分发副本或实质部分时请保留完整的版权和许可声明。

感谢 [Codex-Dynamic-Skin](https://github.com/CCDawn/Codex-Dynamic-Skin) 和 [Codex-Dream-Skin](https://github.com/Fei-Away/Codex-Dream-Skin) 的贡献者。我们从这两个项目中学习了如何为 Codex 桌面窗口添加壁纸。

美术素材和第三方组件各自适用原有条款。详见[授权范围与第三方声明](NOTICE.md)和 [Node.js 许可文件](runtime/LICENSE.txt)。


