import re
import sys
import os
import tempfile

def hex2dec(match):
    numbers = match.group(1).split()
    dec_numbers = [str(int(n, 16)) if n.startswith("0x") or n.startswith("0X") else n for n in numbers]
    return "<" + " ".join(dec_numbers) + ">"

def convert_file(src_file, dst_file):
    with open(src_file, "r") as f:
        content = f.read()

    content = re.sub(r"<([^>]+)>", hex2dec, content)

    # 临时文件实现原子写入
    with tempfile.NamedTemporaryFile(mode='w', delete=False, encoding='utf-8') as tmp:
        tmp_path = tmp.name
        tmp.write(content)

    # 删除目标文件（如果存在）
    if os.path.exists(dst_file):
        os.remove(dst_file)

    # 重命名临时文件到目标文件
    os.rename(tmp_path, dst_file)
    print(f"Conversion done: {src_file} -> {dst_file}")

if __name__ == "__main__":
    if len(sys.argv) != 3:
        print(f"Usage: {sys.argv[0]} <source_file> <target_file>")
        sys.exit(1)

    src_file = sys.argv[1]
    dst_file = sys.argv[2]

    convert_file(src_file, dst_file)
