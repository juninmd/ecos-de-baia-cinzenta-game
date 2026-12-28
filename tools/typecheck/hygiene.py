#!/usr/bin/env python3
"""
Verificação de higiene do projeto Unity (roda dentro de tools/typecheck/check.sh):
1. Todo arquivo/pasta sob Assets/ possui .meta correspondente e nenhum .meta é órfão.
2. Nenhum GUID duplicado em .meta.
3. Todo MonoBehaviour público está num arquivo com o mesmo nome da classe.
4. UNITY_VERSION nos workflows (.github/workflows/*.yml) bate com ProjectSettings/ProjectVersion.txt.
5. Sem colisão de teclas entre GameInput, GameplayInput e WeaponInput.
6. Todo arquivo de Tests/EditMode/ roda em logic/logic.csproj ou está em ONLY_IN_UNITY com o motivo.
"""
import collections
import glob
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
errors = []

# Testes que ainda dependem de classes presas a MonoBehaviour ou à serialização da Unity.
ONLY_IN_UNITY = {
    "CharacterPhysicsTests.cs": "usa RagdollRig (MonoBehaviour) e TimeMath, que mora em TimeController.cs",
    "CombatRulesTests.cs": "usa TimeMath, que mora em TimeController.cs (MonoBehaviour)",
    "EffectsGeometryTests.cs": "usa EnemyShotFx, que chama os efeitos da cena",
    "HintMathTests.cs": "usa HintMath, que mora em TutorialHints.cs (MonoBehaviour)",
    "SaveDataTests.cs": "usa JsonUtility e Application.persistentDataPath",
}


def check_metas_and_guids():
    assets_root = os.path.join(ROOT, "Assets")
    guids = collections.defaultdict(list)
    for dirpath, dirnames, filenames in os.walk(assets_root):
        for d in list(dirnames):
            if d.startswith("."):
                continue
            full = os.path.join(dirpath, d)
            if not os.path.exists(full + ".meta"):
                errors.append(f"Pasta sem .meta: {os.path.relpath(full, ROOT)}")
        for f in filenames:
            if f.startswith("."):
                continue
            full = os.path.join(dirpath, f)
            if f.endswith(".meta"):
                target = full[:-5]
                if not os.path.exists(target):
                    errors.append(f".meta órfão: {os.path.relpath(full, ROOT)}")
                with open(full, "r", errors="ignore") as fp:
                    for line in fp:
                        m = re.match(r"^guid:\s*([0-9a-fA-F]+)", line)
                        if m:
                            guids[m.group(1)].append(os.path.relpath(full, ROOT))
                            break
            else:
                if not os.path.exists(full + ".meta"):
                    errors.append(f"Asset sem .meta: {os.path.relpath(full, ROOT)}")
    for guid, paths in guids.items():
        if len(paths) > 1:
            errors.append(f"GUID duplicado ({guid}): {', '.join(paths)}")


def check_monobehaviour_filenames():
    pattern = os.path.join(ROOT, "Assets", "_Project", "Scripts", "**", "*.cs")
    for path in sorted(glob.glob(pattern, recursive=True)):
        rel = os.path.relpath(path, ROOT)
        if "/Tests/" in rel or "/Editor/" in rel:
            continue
        base_name = os.path.basename(path).replace(".cs", "").split(".")[0]
        with open(path, "r", errors="ignore") as fp:
            txt = fp.read()
        for m in re.finditer(r"public\s+(?:partial\s+)?class\s+(\w+)\s*:\s*MonoBehaviour", txt):
            cls = m.group(1)
            if cls != base_name:
                errors.append(f"MonoBehaviour '{cls}' fora do arquivo '{cls}.cs' (está em {rel})")


def check_unity_version_pin():
    ver_file = os.path.join(ROOT, "ProjectSettings", "ProjectVersion.txt")
    with open(ver_file, "r", errors="ignore") as fp:
        m = re.search(r"m_EditorVersion:\s*(\S+)", fp.read())
    if not m:
        errors.append("Não foi possível ler m_EditorVersion em ProjectSettings/ProjectVersion.txt")
        return
    expected = m.group(1)
    for wf in sorted(glob.glob(os.path.join(ROOT, ".github", "workflows", "*.yml"))):
        with open(wf, "r", errors="ignore") as fp:
            for found in re.findall(r"UNITY_VERSION:\s*(\S+)", fp.read()):
                if found != expected:
                    errors.append(
                        f"UNITY_VERSION={found} em {os.path.relpath(wf, ROOT)} difere de ProjectVersion.txt ({expected})"
                    )


def check_input_key_collisions():
    # Extrai teclas de teclado (kb.<x>Key) em GameplayInput (PlayerRef.cs) e WeaponInput.cs
    def extract_keys(rel_path, start_marker=None):
        with open(os.path.join(ROOT, rel_path), "r", errors="ignore") as fp:
            txt = fp.read()
        if start_marker and start_marker in txt:
            txt = txt.split(start_marker, 1)[1]
        # Ignora dígitos 0-9 (usados em modal de teclado numérico e slots de arma) e Q/E/Enter/Backspace (modal)
        keys = set(re.findall(r"\.([a-zA-Z]+Key)\b", txt))
        modal_or_digits = {f"digit{i}Key" for i in range(10)} | {"eKey", "qKey", "enterKey", "backspaceKey"}
        return keys - modal_or_digits

    weapon_keys = extract_keys("Assets/_Project/Scripts/Weapons/WeaponInput.cs")
    gameplay_keys = extract_keys("Assets/_Project/Scripts/Gameplay/PlayerRef.cs", "class GameplayInput")
    game_keys = extract_keys("Assets/_Project/Scripts/Core/GameInput.cs")

    for name_a, set_a, name_b, set_b in [
        ("WeaponInput", weapon_keys, "GameplayInput", gameplay_keys),
        ("WeaponInput", weapon_keys, "GameInput", game_keys),
        ("GameplayInput", gameplay_keys, "GameInput", game_keys),
    ]:
        overlap = sorted(set_a & set_b)
        if overlap:
            errors.append(f"Colisão de teclas entre {name_a} e {name_b}: {', '.join(overlap)}")


def check_logic_tests_are_wired():
    tests_dir = os.path.join(ROOT, "Assets", "_Project", "Scripts", "Tests", "EditMode")
    with open(os.path.join(ROOT, "tools", "typecheck", "logic", "logic.csproj"), "r") as fp:
        wired = set(re.findall(r"Tests/EditMode/(\w+\.cs)", fp.read()))
    present = {os.path.basename(p) for p in glob.glob(os.path.join(tests_dir, "*.cs"))}
    for name in sorted(present - wired - set(ONLY_IN_UNITY)):
        errors.append(f"{name} não roda sem a Unity: inclua em logic.csproj ou explique em ONLY_IN_UNITY (hygiene.py)")
    for name in sorted(set(ONLY_IN_UNITY) - (present - wired)):
        errors.append(f"{name} está em ONLY_IN_UNITY, mas não existe mais ou já roda em logic.csproj")


check_metas_and_guids()
check_monobehaviour_filenames()
check_unity_version_pin()
check_input_key_collisions()
check_logic_tests_are_wired()

if errors:
    print("== higiene: FALHOU ==")
    for e in errors:
        print("  ERRO:", e)
    sys.exit(1)

print("higiene: OK (.meta, GUIDs, MonoBehaviours, UNITY_VERSION, teclas sem colisão, testes ligados)")
