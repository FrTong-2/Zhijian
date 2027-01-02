# 纸间

**简体中文** · [日本語](ja.md) · [English](../README.md) · [MIT 许可证](../LICENSE)

在 Windows 桌面上用便签和红线整理想法。每个项目都有独立的软木板，切换时，整块板会带着便签和红线一起滑动。

**[下载 Zhijian.exe](https://github.com/FrTong-2/Zhijian/releases/latest/download/Zhijian.exe)** · [查看发布记录](https://github.com/FrTong-2/Zhijian/releases)

使用已安装 .NET Framework 4.8 的 Windows 电脑，双击程序即可运行。右上角的地球按钮可以切换简体中文、日本語和 English。软件会记住选择，保留你写的便签和项目名。

![纸间的中文界面](zh.png)

**试着画一张人物关系图。** 给每个人物写一张便签，换个颜色记线索，再用红线把线索连到发现它的人。写到下一章，按 Ctrl+N 另开一块板。

## 使用方法

| 操作 | 方法 |
| --- | --- |
| 撕一张 | 从左侧拖出一张纸，双击空白处，或按 Ctrl+T。 |
| 写字 | 双击便签编辑。点击纸外或按 Ctrl+Enter 结束。 |
| 移动和换色 | 自由拖动纸面。拉右下角调整大小，右键换色。 |
| 连接想法 | 把大头钉拖到另一张便签。重复一次或右键红线即可解开。 |
| 丢弃 | 拖进废纸篓，只会移除这张便签和相连的线。Ctrl+Z 可一起恢复。 |
| 查看全板 | 拖动空白处平移，滚轮缩放，Ctrl+0 查看全板。 |
| 管理项目 | Ctrl+N 新建，Ctrl+Tab 切换。点右上方尺寸按钮可设置固定宽高或自动扩展。 |

喇叭按钮可以关闭短音效。按 F1 查看帮助。

## 本地数据

程序自动将数据保存在 `%LOCALAPPDATA%\ZhijianNotes\boards.json`，上一个版本是 `boards.json.bak`。文件为明文，不会联网同步。迁移前请先退出程序，再复制整个数据文件夹。

[编译与测试](../README.md#build-and-test)
