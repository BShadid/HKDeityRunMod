import json, re
def load(path):
    s = open(path, encoding='utf-8-sig').read()
    s = re.sub(r'//[^\n]*', '', s)               # line comments
    s = re.sub(r'/\*.*?\*/', '', s, flags=re.S)  # block comments
    s = re.sub(r',(\s*[}\]])', r'\1', s)          # trailing commas
    return json.loads(s)
