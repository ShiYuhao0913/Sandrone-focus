"""让中文变调和词性标注使用同一个分词器。"""

import logging

try:
    import jieba_fast as jieba
    import jieba_fast.posseg as psg
except (ImportError, OSError):
    # 未安装加速包，或 Windows 无法加载其原生扩展时，使用普通版。
    import jieba
    import jieba.posseg as psg

jieba.setLogLevel(logging.CRITICAL)
