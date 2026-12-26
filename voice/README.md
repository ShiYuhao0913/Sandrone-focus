# 在本机重新生成工坊语音

桌面应用直接播放预制音频。只有修改台词或重新合成时才需要这里的工具。仓库收录了应用使用的 [46 条台词和随机种子](lines.json) 及对应的 [试听音频](../试听/)。编号沿用原有次序，跳过 06。

## 从一条台词开始

以下命令在仓库根目录执行。先用 Python 3.11 校验素材，这一步只依赖标准库。若权重仍是 Git LFS 指针，先在能连接仓库时运行 `git lfs pull`。

~~~powershell
python voice/synthesize.py --check
python -m unittest discover -s voice
~~~

按 [根目录说明](../README.md) 准备好 Python 推理环境和 [依赖](requirements.txt) 后，即可断网合成。脚本会依次使用命令行指定的 FFmpeg、系统 PATH 中的 FFmpeg 或 imageio-ffmpeg 提供的可执行文件。推理不需要 API 密钥，也不会启动网页服务。

~~~powershell
python voice/synthesize.py --ids 21
python voice/synthesize.py --ids 01 23 33 --output voice/output
~~~

默认使用 CPU，输出位于 `voice/output/`，同名文件会跳过。省略 `--ids` 可合成全部台词。使用 `--ffmpeg 路径` 指定 FFmpeg，安装兼容的 CUDA 版 PyTorch 后可用 `--device cuda` 开启半精度推理。

修改 [lines.json](lines.json) 的 `text` 字段后，运行 `python voice/synthesize.py --ids 21 --force` 可覆盖输出目录内的第 21 条。先试听，再将需要的 WAV 放回根目录的 `试听/` 并重新编译桌面应用。为保留程序内的关联，请沿用文件名和编号。新增台词还需要在应用中设置触发条件。

## 如何复现原来的声音

工具会依次拼接 [01.wav](reference/01.wav) 与 [04.wav](reference/04.wav)，中间插入 0.2 秒静音。对应的参考文本是「一块……还是两块呢？哼，那也算。」

模型版本为 v2ProPlus，参考音频与目标台词均使用中文模式，语速为 1，按整句推理。输出为 32 kHz 单声道、16 位 PCM WAV。

| 用途 | 本地位置 |
| --- | --- |
| 角色语义和声学权重 | models/Sandrone-e30.ckpt、models/Sandrone_e16_s320.pth |
| 参考音频特征 | models/chinese-hubert-base/ |
| 中文文本特征 | models/chinese-roberta-wwm-ext-large/ |
| 声纹 | engine/GPT_SoVITS/pretrained_models/sv/ |
| 多音字读音和字典 | engine/GPT_SoVITS/text/G2PWModel/ |

六份权重合计约 1.91 GB。工具会根据 [SHA256SUMS](SHA256SUMS) 核对全部权重和两段参考音频，再加载本地引擎。只从可信来源获取权重和代码。

原始 01 至 20 号使用 CUDA，21 至 47 号使用 CPU。CPU 模式沿用原有的峰值限制。不同设备或依赖版本可能生成略有差异的波形。可用以下命令对照本机生成的文件与预制版。

~~~powershell
Get-FileHash -LiteralPath 'voice/output/21-米哈游启动器.wav', '试听/21-米哈游启动器.wav'
~~~

## 引擎和基础模型来源

上游引擎来自 [GPT-SoVITS 20250606v2pro](https://github.com/RVC-Boss/GPT-SoVITS/tree/d7c2210da8c013e81a94bfc7b811a477c99fd506)，随附 [引擎许可](engine/LICENSE)。原始下载记录指向 [基础模型](https://huggingface.co/lj1995/GPT-SoVITS/tree/8f8857563c040d542de108a2c18b0425abd6c9c5) 和 [多音字模型](https://huggingface.co/XXXXRT/GPT-SoVITS-Pretrained/tree/0c47645e02a7bc3688d7b263b0042c81e3cd82cd)。代码、权重和音频的授权应分别核对。
