#!/usr/bin/env sh
# OpenCakeTools 启动脚本（Linux / macOS）
set -e
cd "$(dirname "$0")"

if command -v python3 >/dev/null 2>&1; then
    PY=python3
elif command -v python >/dev/null 2>&1; then
    PY=python
else
    echo "没有找到 Python。请先安装 Python 3.9 或更高版本：https://www.python.org/downloads/"
    exit 1
fi

if ! "$PY" -c 'import sys; sys.exit(0 if sys.version_info >= (3, 9) else 1)' 2>/dev/null; then
    echo "Python 版本过低（需要 3.9+）：$("$PY" -V 2>&1)"
    exit 1
fi

exec "$PY" backend/app.py "$@"
