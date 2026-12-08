"""Add the analysis folder to sys.path so tests can import the modules directly."""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
