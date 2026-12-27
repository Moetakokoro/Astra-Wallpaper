# Astra Wallpaper v1.3 · Windows x64

by **萌田ひびき & Astra**  
*星と響きの物語*

Astra Wallpaper（AW）是一款非官方的 Codex 桌面小工具。你可以为聊天窗口换上喜欢的壁纸，也可以只在标题栏查看剩余额度。

## 第一次启动

请先安装兼容的 Windows 桌面版 Codex（`OpenAI.Codex` 应用包）。AW 需要 Windows PowerShell 和 .NET Framework 4.8，已内置 Node.js。

> **仅在可信电脑上使用。** 启动器未签名。AW 会为 Codex 开启本机调试端口，其他本机程序可能通过它访问已登录的页面。**单独退出 AW 不会关闭端口。** 处理敏感任务前，请彻底退出 ChatGPT / Codex，再从官方入口启动。

1. 将压缩包**完整解压**到你可以写入的文件夹，保留程序和子文件夹在一起。
2. 保存手头的工作。如果 ChatGPT / Codex 已经打开，请从应用菜单或系统托盘彻底退出。只关窗口可能仍会在后台运行。
3. 双击 `AstraWallpaper.exe`，AW 会自动启动 Codex。以后想用壁纸时，也从这里启动。
4. 点击任务栏右下角的**三星图标**打开控制面板。找不到图标时，展开隐藏图标列表，或再次双击 `AstraWallpaper.exe`。

第一次打开，迎接你的是《星光的回响》和深色星空面板。壁纸可见度、聊天区透明度均为 100%，壁纸与剩余额度显示默认开启。

> ✦ **推荐在 Codex 中开启深色模式。** 搭配《星光的回响》，夜空更深邃，湖面的点点灯火更醒目，白色文字也更容易读清。
>
> 在 Codex 窗口按 `Ctrl` + `,`（逗号）打开设置，进入「外观」→「主题」，选择「深色」。AW 面板右上角的日夜切换只改变面板本身的外观。

如果你创建了桌面快捷方式，可以在快捷方式的「属性 → 更改图标」里选用 `assets\icons\Astra-Orion.ico`，让三颗星避开左下角的小箭头。

## 换一张壁纸

点击「更换壁纸」。如果预览区只有星空，直接点「点击选择壁纸」。选好图片后，打开「启用壁纸」，点击**「保存设置」**。

- **壁纸可见度**控制整张图片的浓淡。觉得背景抢眼时，先调低这一项。
- **聊天区透明度**控制聊天面板透出多少壁纸。想让文字更好读，可以单独调低这一项。

支持不超过 10 MiB 的 PNG、JPG 和 JPEG。图片会居中铺满窗口，边缘可能被裁剪。保存时，AW 会将外部图片复制到 `wallpapers` 文件夹。

右上角的太阳或月亮可以切换面板主题，切换后立即保存。其他改动请先点「保存设置」，再按 Esc 或点 × 收起面板。

## 查看剩余额度

打开「显示剩余额度」并保存。聊天标题栏的 **5h** 和 **7d** 分别显示 5 小时和每周的剩余百分比。窗口较窄时，提示会缩成星星或暂时隐藏。

将鼠标停在星星上或单击它，即可查看本地重置时间、可用重置卡数量和最近的到期时间。卡片到期前 48 小时内，星星会变色提醒。AW 不会自动用卡。

标题栏圆环和第三条进度条显示当前对话的上下文占用。淡紫色表示低于 70%，橙色表示 70% 至不足 90%，珊瑚红表示 90% 及以上。AW 在本机读取对应会话日志末尾，用最近一次请求的总 token 数除以模型上下文窗口大小，向下取整。读数随日志更新，压缩后可能回落，无法匹配时显示「—」。日志可能含有聊天内容，AW 只提取用量数据，不上传日志。

额度约每 5 分钟刷新一次，关闭显示并保存后停止查询。「—」表示暂时没有数据。如果额度与桌面端不一致，请检查本机 Codex CLI 登录的账号，AW 显示的是该账号的额度。

## 恢复默认背景或退出

- **暂时隐藏壁纸**　右键点击托盘三星，选择「恢复默认背景」。选图、滑块和额度设置都会保留，重新勾选「启用壁纸」即可恢复。
- **结束使用**　从菜单或托盘彻底退出 ChatGPT / Codex，AW 随后会自动退出。选择「退出 Astra Wallpaper」只会退出 AW，Codex 和调试端口仍在运行。

把鼠标停在控制面板左上角的三颗星上，还能看到版本和我们的署名。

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

### 星与响的画册 · 插画推荐

点击画名，前往画师的 Pixiv 作品页。以下是我们为画作取的昵称，安装包仅收录链接。请遵循画师的使用说明。

| 作品 | 画师 | 画中一刻 |
| --- | --- | --- |
| [雨中站台](https://www.pixiv.net/artworks/90634766) | hiromumaru | 少女还在读书，一条大鱼游进了雨中的站台。 |
| [沿海末班车](https://www.pixiv.net/artworks/98260510) | sugi87 | 夕阳把云朵、渔船和车厢都染成了橘红色。 |
| [深海书房](https://www.pixiv.net/artworks/106952552) | enfance | 水面漏下的光，刚好照到摊开的书页上。 |
| [林间神社](https://www.pixiv.net/artworks/51099571) | kikivi | 白狐与巫女之间，树荫为对话留出了一片空地。 |
| [响与海风](https://www.pixiv.net/artworks/39298840) | 417rilana | 帽子被海风吹走了，响恰好回过头来。 |
| [盛夏道口](https://www.pixiv.net/artworks/82619863) | mclelun | 过了铁路道口就是海，还有一整片夏天的蓝。 |

## 小龙娘的形象与鸣谢

感谢 [ZipZipPipe](https://space.bilibili.com/4168597) 创作并分享 GPT 龙娘。Astra Twinkle 的形象参考了[《大AI和小AI们》](https://www.bilibili.com/video/BV1tE9XBbErS/)中的白发龙娘，星空服饰参考了作者发布的[《GPT-6 Astra》](https://www.bilibili.com/opus/1244428286878023718)。

我们借助 AI 为她设计了指尖托起小星星的姿势和露出小虎牙的笑容，并为 Astra Wallpaper 制作了面板立绘、头像图标和壁纸《星光的回响》。感谢作者在[《“亿万”身家的她们》](https://www.bilibili.com/video/BV1bARXBYEZz/)的简介中表达对再创作的支持。

以上角色美术用于本项目的非商业二次创作，不随程序代码一并授权。如需另行使用或分发，请核实相关权利人的许可范围。

## 程序许可与致谢

© 2026 萌田ひびき。Astra Wallpaper 自有程序代码采用 [MIT 许可证](LICENSE)。你可以使用、修改、分发和商用这些代码，分发副本或实质部分时请保留完整的版权和许可声明。

感谢 [Codex-Dynamic-Skin](https://github.com/CCDawn/Codex-Dynamic-Skin) 和 [Codex-Dream-Skin](https://github.com/Fei-Away/Codex-Dream-Skin) 的贡献者。我们从这两个项目中学习了如何为 Codex 桌面窗口添加壁纸。

美术素材和第三方组件各自适用原有条款。详见[授权范围与第三方声明](NOTICE.md)和 [Node.js 许可文件](runtime/LICENSE.txt)。
