"""从本地 GPT-SoVITS 权重重新合成工坊台词，不启动服务或播放音频。"""

import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import sys
import tempfile
import wave


ROOT = Path(__file__).resolve().parent
ENGINE = ROOT / "engine"
MODELS = ROOT / "models"
G2PW = ENGINE / "GPT_SoVITS/text/G2PWModel"
REFERENCES = [ROOT / "reference" / name for name in ("01.wav", "04.wav")]
RATE = 32000
PATHS = {
    "t2s_weights_path": MODELS / "Sandrone-e30.ckpt",
    "vits_weights_path": MODELS / "Sandrone_e16_s320.pth",
    "bert_base_path": MODELS / "chinese-roberta-wwm-ext-large",
    "cnhuhbert_base_path": MODELS / "chinese-hubert-base",
}


def read_lines():
    items = json.loads((ROOT / "lines.json").read_text(encoding="utf-8-sig"))
    lines = {}
    for row in items:
        name = row["name"]
        if not re.fullmatch(r"[0-9]{2}-[\w-]+", name):
            raise ValueError(f"文件名应形如 01-开工，实际为 {name!r}")
        number = int(name[:2])
        if number in lines or not row["text"].strip() or not isinstance(row["seed"], int):
            raise ValueError(f"请检查 {name} 的编号、台词或种子。")
        lines[number] = row
    if not lines:
        raise ValueError("台词清单为空。")
    return lines


def check_assets():
    for line in (ROOT / "SHA256SUMS").read_text(encoding="utf-8").splitlines():
        digest, filename = line.split("  ", 1)
        path = ROOT / filename
        if not path.is_file() or path.stat().st_size < 1024:
            raise ValueError(f"缺少完整文件 {filename}，请在仓库根目录运行 git lfs pull。")
        with path.open("rb") as stream:
            if hashlib.file_digest(stream, "sha256").hexdigest() != digest:
                raise ValueError(f"{filename} 校验失败，请核对文件来源或重新拉取。")
    for path in [
        ENGINE / "GPT_SoVITS/TTS_infer_pack/TTS.py",
        ENGINE / "tools/my_utils.py",
        PATHS["bert_base_path"] / "config.json",
        PATHS["bert_base_path"] / "tokenizer.json",
        PATHS["cnhuhbert_base_path"] / "config.json",
        PATHS["cnhuhbert_base_path"] / "preprocessor_config.json",
        G2PW / "config.py",
        G2PW / "MONOPHONIC_CHARS.txt",
        G2PW / "POLYPHONIC_CHARS.txt",
        G2PW / "bopomofo_to_pinyin_wo_tune_dict.json",
        G2PW / "char_bopomofo_dict.json",
    ]:
        if not path.is_file():
            raise ValueError(f"缺少引擎或模型文件 {path.relative_to(ROOT)}")
    for path in REFERENCES:
        with wave.open(str(path), "rb") as clip:
            if clip.getframerate() != RATE or clip.getnchannels() != 1:
                raise ValueError(f"{path.name} 应为 32 kHz 单声道音频。")


def prepare_ffmpeg(binary, work):
    if not binary and shutil.which("ffmpeg"):
        return
    if not binary:
        try:
            import imageio_ffmpeg
        except ImportError:
            raise ValueError("找不到 FFmpeg。请安装 imageio-ffmpeg 或使用 --ffmpeg 指定可执行文件。") from None
        binary = Path(imageio_ffmpeg.get_ffmpeg_exe())
    # 上游按固定命令名查找 FFmpeg。优先保留原目录，确保共享版能加载相邻的 DLL。
    binary = binary.resolve(strict=True)
    name = "ffmpeg.exe" if os.name == "nt" else "ffmpeg"
    if binary.name != name:
        local = work / name
        try:
            os.link(binary, local)
        except OSError:
            shutil.copy2(binary, local)
        binary = local
    os.environ["PATH"] = str(binary.parent) + os.pathsep + os.environ.get("PATH", "")


def offline_only(event, args):
    if event in {"socket.connect", "socket.bind", "socket.getaddrinfo"}:
        raise OSError("本地试音已禁用网络请求和监听。")


def generate(todo, args, work):
    sys.addaudithook(offline_only)
    sys.dont_write_bytecode = True
    os.environ.update(
        HF_HUB_OFFLINE="1", TRANSFORMERS_OFFLINE="1", HF_HUB_DISABLE_TELEMETRY="1",
        GRADIO_ANALYTICS_ENABLED="False",
        TORCH_FORCE_WEIGHTS_ONLY_LOAD="1", TOKENIZERS_PARALLELISM="false",
        HF_HOME=str(work / "hf"), MPLCONFIGDIR=str(work / "mpl"),
        NUMBA_CACHE_DIR=str(work / "numba"), OMP_NUM_THREADS="4", MKL_NUM_THREADS="4",
        OPENBLAS_NUM_THREADS="1", bert_path=PATHS["bert_base_path"].as_posix(),
    )
    if args.device == "cpu":
        os.environ["CUDA_VISIBLE_DEVICES"] = "-1"
    prepare_ffmpeg(args.ffmpeg, work)
    # 声纹模型和多音字字典由上游按工作目录定位，其余权重直接传绝对路径。
    os.chdir(ENGINE)
    sys.path[:0] = [str(ENGINE / "GPT_SoVITS"), str(ENGINE)]
    import numpy as np
    import soundfile as sf
    import torch
    torch.set_num_threads(4)
    torch.set_num_interop_threads(1)
    if args.device == "cuda" and not torch.cuda.is_available():
        raise ValueError("无法使用 CUDA，请使用默认 CPU 模式。")
    from TTS_infer_pack.TTS import TTS, TTS_Config
    from utils import HParams

    torch.serialization.add_safe_globals([HParams])
    first, last = [sf.read(path)[0] for path in REFERENCES]
    ref = work / "reference.wav"
    sf.write(ref, np.concatenate([first, np.zeros(RATE // 5), last]), RATE, subtype="PCM_16")
    config = TTS_Config({"custom": {
        "version": "v2ProPlus", "device": args.device, "is_half": args.device == "cuda",
        **{key: path.as_posix() for key, path in PATHS.items()},
    }})
    config.configs_path = str(work / "tts.yaml")
    engine = TTS(config)
    if engine.configs.version != "v2ProPlus":
        raise ValueError("模型版本应为 v2ProPlus。")
    for row, target in todo:
        chunks = list(engine.run({
            "text": row["text"], "text_lang": "all_zh", "ref_audio_path": ref.as_posix(),
            "prompt_text": "一块……还是两块呢？哼，那也算。", "prompt_lang": "all_zh",
            "text_split_method": "cut0", "seed": row["seed"], "batch_size": 1,
            "parallel_infer": False, "speed_factor": 1.0, "return_fragment": False,
        }))
        if len(chunks) != 1:
            raise ValueError(f"{target.name} 没有返回完整音频。")
        rate, audio = chunks[0]
        if rate != RATE or audio.dtype != np.int16 or audio.ndim != 1 or len(audio) <= rate:
            raise ValueError(f"{target.name} 的格式或时长异常。")
        peak = np.max(np.abs(audio.astype(float)))
        if peak <= 1000:
            raise ValueError(f"{target.name} 音量过低，请检查推理结果。")
        if args.device == "cpu" and peak > 31500:
            audio = (audio.astype(float) * (31500 / peak)).astype(np.int16)
        generated = work / "output.wav"
        sf.write(generated, audio, rate, subtype="PCM_16")
        if args.force or not target.exists():
            generated.replace(target)
            print(f"已生成 {target.name}，时长 {len(audio) / rate:.2f} 秒。", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="仅校验台词、权重、字典及参考音频")
    parser.add_argument("--ids", type=int, nargs="+", help="指定台词编号，默认生成全部")
    parser.add_argument("--device", choices=("cpu", "cuda"), default="cpu", help="推理设备，默认 CPU")
    parser.add_argument("--ffmpeg", type=Path, help="指定 FFmpeg 可执行文件")
    parser.add_argument("--output", type=Path, default=ROOT / "output", help="默认输出到 voice/output")
    parser.add_argument("--force", action="store_true", help="覆盖输出目录的同名音频")
    args = parser.parse_args()
    lines = read_lines()
    ids = list(dict.fromkeys(args.ids or lines))
    if missing := set(ids) - lines.keys():
        parser.error(f"清单中没有这些编号 {sorted(missing)}")
    check_assets()
    if args.check:
        print(f"已核对 {len(lines)} 条台词、6 个权重、2 段参考音频及必要配置。")
        return
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    todo = []
    for number in ids:
        row = lines[number]
        target = output / (row["name"] + ".wav")
        if args.force or not target.exists():
            todo.append((row, target))
    if not todo:
        print("已跳过同名音频。需要重新生成时请指定 --force。")
        return
    with tempfile.TemporaryDirectory(dir=output, prefix=".voice-") as temp:
        generate(todo, args, Path(temp))


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, ImportError, wave.Error) as exc:
        sys.exit(f"试音失败，{exc}")
