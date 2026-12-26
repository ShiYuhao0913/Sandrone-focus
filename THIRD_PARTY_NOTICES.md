# 项目与素材说明

工坊自习室是以《原神》角色桑多涅为主题的非官方个人自习工具，包含本地语音提醒、机械城营造和角色行程展示。项目未获游戏官方背书。

## 桌面程序

- Windows x64 便携版包含 .NET 9 运行时与 Windows Desktop 组件。随附的许可与第三方声明见 [licenses/dotnet/LICENSE.TXT](licenses/dotnet/LICENSE.TXT)、[Windows Desktop 许可](licenses/dotnet/WINDOWS-DESKTOP-LICENSE.txt) 和 [licenses/dotnet/THIRD-PARTY-NOTICES.TXT](licenses/dotnet/THIRD-PARTY-NOTICES.TXT)。
- 机械人偶图标为本项目原创，由源码仓库中的 `tools/New-WorkshopIcon.ps1` 绘制，输出至 `src/Assets/Workshop.ico`。程序、窗口和系统托盘共用这套图标。
- 插画、界面截图和演示画面来自工坊自习室项目。角色相关素材与合成语音均单独管理。当前随附文件没有给出这些素材的公开再分发许可。
- Windows 系统字体和系统语音由操作系统提供，项目未复制字体或系统语音包。

## 可选的本地角色模型

3.7.0 的「跟随桑多涅」可以读取用户已有的 `桑多涅.pmx` 和同目录下的 `tex` 贴图。**模型提供方为 miHoYo，模型改造者为观海。** Git 仓库、便携包和完整下载包均不收录这套角色模型、贴图或其原始压缩包。语音制作的模型权重与这套三维素材分开管理。

该模型随附的 `readme【一定要看】.txt` 明确禁止二次分发、拆取部件用于改造其他模型及商业使用。使用前请阅读并遵守随附说明。请勿把原文件提交到 Git 仓库或加入分享包。

载入后，程序仅在本机记录所选文件的路径，不上传模型或贴图。找不到可用文件时，画面使用项目原创的巡检人偶。

## 可选的语音制作工具

- 源码仓库的 `voice/engine` 收录 [GPT-SoVITS 20250606v2pro 的推理代码](https://github.com/RVC-Boss/GPT-SoVITS/tree/d7c2210da8c013e81a94bfc7b811a477c99fd506)，保留上游的 `voice/engine/LICENSE`。BigVGAN、AP_BWE 等组件的许可分别保存在对应子目录中。这里提供中文推理流程，增加了普通版 jieba 分词兼容，并延后加载网页和训练工具的依赖。
- 角色权重为 Sandrone-e30、Sandrone_e16_s320。两段参考音频取自项目原有的「冬日茶会」录音素材。配套使用中文 HuBERT、RoBERTa、ERes2Net 声纹模型与 g2pW 多音字模型。
- 请单独核实模型、参考音频、生成声音和角色图像的使用及传播授权。引擎的代码许可不代表这些资源也采用同一许可。仓库未对这些素材另作授权。
- Python 依赖与 FFmpeg 由需要制作语音的用户另行安装，其许可见对应项目。使用桌面程序无需安装这些工具。
