"""运行 python -m unittest discover -s voice，无需安装推理依赖。"""

from pathlib import Path
import unittest
from unittest.mock import patch
import wave

import synthesize


class VoiceTests(unittest.TestCase):
    def test_models_and_reference_audio(self):
        synthesize.check_assets()

    def test_shipped_audio(self):
        lines = synthesize.read_lines()
        folder = synthesize.ROOT.parent / "试听"
        # 保留已发布提醒的编号，移除未接入桌面监督的 06 号后不重新编号。
        self.assertEqual(set(range(1, 48)) - {6}, set(lines))
        self.assertEqual({item["name"] for item in lines.values()}, {p.stem for p in folder.glob("*.wav")})
        for path in folder.glob("*.wav"):
            with self.subTest(path=path.name), wave.open(str(path)) as clip:
                self.assertEqual(clip.getparams()[:3], (1, 2, synthesize.RATE))
                self.assertGreater(clip.getnframes(), clip.getframerate())

    def test_duplicate_or_invalid_names(self):
        line = '{"name":"01-开工","text":"开工","seed":42}'
        for data in (f"[{line},{line}]", "[" + line.replace("开工", "../越界") + "]"):
            with patch.object(Path, "read_text", return_value=data):
                with self.assertRaises(ValueError):
                    synthesize.read_lines()

    def test_lfs_pointer(self):
        with patch.object(Path, "stat") as stat:
            stat.return_value.st_mode = 0o100644
            stat.return_value.st_size = 132
            with self.assertRaisesRegex(ValueError, "git lfs pull"):
                synthesize.check_assets()


if __name__ == "__main__":
    unittest.main()
