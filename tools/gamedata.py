"""Reads any script on a game object with real field names, PlayMaker machines included (used by scout.py).
Needs the game's Managed folder beside the staged files, and: pip install --break-system-packages UnityPy TypeTreeGeneratorAPI"""
import os, struct
import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator

FLAT = {"int": ("i", 4), "SInt32": ("i", 4), "unsigned int": ("I", 4), "UInt32": ("I", 4), "float": ("f", 4), "double": ("d", 8),
        "SInt64": ("q", 8), "long long": ("q", 8), "UInt64": ("Q", 8), "unsigned long long": ("Q", 8), "UInt8": ("B", 1), "SInt8": ("b", 1),
        "char": ("B", 1), "bool": ("B", 1), "SInt16": ("h", 2), "short": ("h", 2), "UInt16": ("H", 2), "unsigned short": ("H", 2)}

class Data:
    def __init__(self, d, unity="2020.2.2f1"):
        self.d = d
        self.gen = TypeTreeGenerator(unity); self.gen.load_local_dll_folder(os.path.join(d, "Managed"))
        gg = UnityPy.load(os.path.join(d, "globalgamemanagers.assets"))
        self.scripts = {o.path_id: o for o in gg.objects if o.type.name == "MonoScript"}
        self.cls, self.tree = {}, {}

    def klass(self, o):
        pid = struct.unpack_from("<q", o.get_raw_data(), 20)[0]
        if pid not in self.cls:
            s = self.scripts.get(pid); s = s and s.read()
            self.cls[pid] = (s.m_ClassName, s.m_Namespace, s.m_AssemblyName) if s else ("script", "", "")
        return self.cls[pid]

    def nodes(self, k):
        if k not in self.tree:
            n, ns, a = k
            t = self.gen.get_nodes_up(a if a.endswith(".dll") else a + ".dll", (ns + "." if ns else "") + n)
            def fix(c):
                # Two slips in the generated layout: m_Enabled isn't padded, and a List<string> is typed "string".
                if c.m_Type == "string" and c.m_Children and c.m_Children[0].m_Children and c.m_Children[0].m_Children[1].m_Type != "char":
                    c.m_Type = "vector"
                for x in c.m_Children: fix(x)
            for c in t.m_Children:
                if c.m_Name == "m_Enabled": c.m_MetaFlag = 0x4000
            fix(t); self.tree[k] = t
        return self.tree[k]

    def read(self, o):
        """(class name, fields). Raises if the layout doesn't fit; 'left' in the fields' '_left' is bytes unread (0 = perfect)."""
        k = self.klass(o); b = o.get_raw_data(); p = [0]
        def al(): p[0] = (p[0] + 3) & ~3
        def go(n):
            if n.m_Type in FLAT and not n.m_Children:
                f, s = FLAT[n.m_Type]; v = struct.unpack_from("<" + f, b, p[0])[0]; p[0] += s
            elif n.m_Type == "string":
                s = struct.unpack_from("<i", b, p[0])[0]; p[0] += 4
                if not 0 <= s <= len(b) - p[0]: raise ValueError(f"{k[0]}: bad string at {p[0]}")
                v = b[p[0]:p[0] + s].decode("utf8", "replace"); p[0] += s; al()
            elif n.m_Children and n.m_Children[0].m_Type == "Array":
                e = n.m_Children[0].m_Children[1]; s = struct.unpack_from("<i", b, p[0])[0]; p[0] += 4
                if not 0 <= s <= len(b) - p[0]: raise ValueError(f"{k[0]}.{n.m_Name}: bad list at {p[0]}")
                if e.m_Type in ("UInt8", "char"): v = b[p[0]:p[0] + s]; p[0] += s
                else: v = [go(e) for _ in range(s)]
                al()
            else: v = {c.m_Name: go(c) for c in n.m_Children}
            if (n.m_MetaFlag or 0) & 0x4000: al()
            return v
        v = go(self.nodes(k)); v["_left"] = len(b) - p[0]
        return k[0], v

class Ref:
    """Turns a PPtr dict into a name, reaching into other files only if they're staged."""
    def __init__(self, e, d):
        self.f = list(e.files.values())[0]; self.d = d; self.other = {}
        self.home = {o.path_id: o for o in e.objects}
    def obj(self, p):
        f, i = p.get("m_FileID", 0), p.get("m_PathID", 0)
        if not i: return None
        if f == 0: return self.home.get(i)
        x = self.f.externals[f - 1].path
        if x not in self.other:
            q = os.path.join(self.d, x)
            self.other[x] = {o.path_id: o for o in UnityPy.load(q).objects} if os.path.exists(q) else None
        t = self.other[x]
        return t and t.get(i)
    def name(self, p):
        if not p or not p.get("m_PathID"): return "none"
        o = self.obj(p)
        if o is None:
            f = p["m_FileID"]; return f"<{self.f.externals[f - 1].path if f else 'here'}#{p['m_PathID']}>"
        try:
            n = o.peek_name() if hasattr(o, "peek_name") else None
            if not n:
                r = o.read(check_read=False); g = getattr(r, "m_GameObject", None); n = g.read().m_Name if g else "?"
        except Exception: n = "?"
        return f"{n}({o.type.name})"

KIND = ("Integer Boolean Float String Color ObjectReference LayerMask Enum Vector2 Vector3 Vector4 Rect Array Character AnimationCurve FsmFloat FsmInt "
        "FsmBool FsmString FsmGameObject FsmOwnerDefault FunctionCall FsmAnimationCurve FsmEvent FsmObject FsmColor Unsupported GameObject FsmVector3 "
        "LayoutOption FsmRect FsmEventTarget FsmMaterial FsmTexture Quaternion FsmQuaternion FsmProperty FsmVector2 FsmTemplateControl FsmVar CustomClass FsmArray FsmEnum").split()

def short(v):
    if isinstance(v, float): return f"{v:g}"
    if isinstance(v, dict) and set(v) <= set("xyzwrgba"): return "(" + ",".join(f"{x:g}" for x in v.values()) + ")"
    return str(v)

def machine(t, ref):
    f = t["fsm"]; out = [f"machine '{f['name']}' starts at '{f['startState']}'" + ("" if t["_left"] == 0 else f" ({t['_left']} bytes unread)")]
    v = f["variables"]; vs = []
    for k, l in v.items():
        if k.endswith("Variables"):
            for x in l:
                val = x.get("value"); val = ref.name(val) if isinstance(val, dict) and "m_PathID" in val else short(val)
                if val not in ("", "none", "0", "None"): vs.append(f"{x['name']}={val}")
    if vs: out.append("  vars: " + "; ".join(vs))
    if f["globalTransitions"]: out.append("  from anywhere: " + "; ".join(f"{x['fsmEvent']['name']} -> {x['toState']}" for x in f["globalTransitions"]))
    def fv(x):
        if isinstance(x, dict):
            if x.get("useVariable") and x.get("name"): return "$" + x["name"]
            if "value" in x:
                y = x["value"]; return ref.name(y) if isinstance(y, dict) and "m_PathID" in y else repr(y) if isinstance(y, str) else short(y)
        return str(x)[:160]
    for s in f["states"]:
        out.append(f"  [{s['name']}]  " + "; ".join(f"{x['fsmEvent']['name']} -> {x['toState']}" for x in s["transitions"]))
        a = s["actionData"]; b = a["byteData"]; old = f["dataVersion"] < 2
        def val(i):
            k = a["paramDataType"][i]; k = KIND[k] if k < len(KIND) else str(k); q = a["paramDataPos"][i]; n = a["paramByteDataSize"][i]
            try:
                if k in ("Integer", "Enum", "LayerMask"): return str(struct.unpack_from("<i", b, q)[0])
                if k == "Boolean": return str(bool(b[q]))
                if k == "Float": return f"{struct.unpack_from('<f', b, q)[0]:g}"
                if k in ("String", "FsmEvent"):
                    r = a["stringParams"][q] if not old and a.get("stringParams") else bytes(b[q:q + n]).decode("utf8", "replace"); return ("!" + r if k == "FsmEvent" else repr(r)) if r else ""
                if k in ("ObjectReference", "GameObject"): return ref.name(a["unityObjectParams"][q])
                if k == "FsmOwnerDefault":
                    r = a["fsmOwnerDefaultParams"][q]; return "" if r["ownerOption"] == 0 else fv(r["gameObject"])
                if k == "FsmEventTarget":
                    r = a["fsmEventTargetParams"][q]; return {0: "self", 1: "object", 2: "object's machine", 4: "everyone", 5: "host", 6: "sub"}.get(r["target"], str(r["target"])) + ":" + fv(r["gameObject"]["gameObject"]) + "/" + fv(r["fsmName"])
                if k == "FsmProperty":
                    r = a["fsmPropertyParams"][q]; return f"{r.get('TargetTypeName')}.{r.get('PropertyName')}"
                if k == "FunctionCall":
                    r = a["functionCallParams"][q]; return f"{r['FunctionName']}({r['parameterType']})"
                key = {"FsmFloat": "fsmFloatParams", "FsmInt": "fsmIntParams", "FsmBool": "fsmBoolParams", "FsmString": "fsmStringParams", "FsmGameObject": "fsmGameObjectParams", "FsmObject": "fsmObjectParams",
                       "FsmVector3": "fsmVector3Params", "FsmVector2": "fsmVector2Params", "FsmColor": "fsmColorParams", "FsmVar": "fsmVarParams", "FsmEnum": "fsmEnumParams", "FsmMaterial": "fsmObjectParams"}.get(k)
                if old and k in ("FsmFloat", "FsmInt", "FsmBool"):
                    w = 1 if k == "FsmBool" else 4; var = b[q + w]; nm = bytes(b[q + w + 1:q + n]).decode("utf8", "replace")
                    if var and nm: return "$" + nm
                    return str(bool(b[q])) if k == "FsmBool" else f"{struct.unpack_from('<f' if k == 'FsmFloat' else '<i', b, q)[0]:g}"
                if old and k in ("FsmVector3", "FsmVector2", "FsmColor"):
                    w = {"FsmVector3": 3, "FsmVector2": 2, "FsmColor": 4}[k]; nm = bytes(b[q + 4 * w + 1:q + n]).decode("utf8", "replace")
                    return "$" + nm if b[q + 4 * w] and nm else "(" + ",".join(f"{z:g}" for z in struct.unpack_from(f"<{w}f", b, q)) + ")"
                if key: return fv(a[key][q])
                if k == "Array": return f"[{a['arrayParamSizes'][q]}]"
                return k
            except Exception as x: return f"?{k}"
        for j, n in enumerate(a["actionNames"]):
            i0 = a["actionStartIndex"][j]; i1 = a["actionStartIndex"][j + 1] if j + 1 < len(a["actionNames"]) else len(a["paramName"])
            ps = [(a["paramName"][i], val(i)) for i in range(i0, i1)]
            off = "" if a["actionEnabled"][j] else "(off) "
            out.append(f"      {off}{n.split('.')[-1]}(" + ", ".join(f"{x}={y}" if x else y for x, y in ps if y not in ("", "none")) + ")")
    return "\n".join(out)
