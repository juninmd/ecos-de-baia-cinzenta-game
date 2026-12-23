#!/usr/bin/env python3
"""
Confere o GITHUB_TOKEN dos workflows (.github/workflows/*.yml) em menor privilégio:
1. O bloco permissions do nível do workflow existe e não concede nenhuma escrita.
2. Toda escrita (contents, pages, id-token, checks...) é declarada no próprio job que precisa dela.
3. Job que usa game-ci/unity-test-runner com githubToken (o padrão é github.token) tem checks: write,
   senão a criação do check run responde 403 e o passo reprova mesmo com os testes verdes.
Precisa de PyYAML (python3 -m pip install pyyaml).
"""
import glob
import os
import sys

import yaml

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
errors = []


def writes(perms):
    if perms in ("write-all",):
        return {"*"}
    if not isinstance(perms, dict):
        return set()
    return {k for k, v in perms.items() if v == "write"}


def uses_test_runner_with_token(job):
    for step in job.get("steps") or []:
        if str(step.get("uses", "")).startswith("game-ci/unity-test-runner@"):
            token = (step.get("with") or {}).get("githubToken", "${{ github.token }}")
            if str(token).strip():
                return True
    return False


for path in sorted(glob.glob(os.path.join(ROOT, ".github", "workflows", "*.yml"))):
    rel = os.path.relpath(path, ROOT)
    with open(path, encoding="utf-8") as fh:
        wf = yaml.safe_load(fh)
    top = wf.get("permissions")
    if top is None:
        errors.append(f"{rel}: sem bloco permissions no workflow (o token herda o padrão do repositório)")
    elif writes(top):
        errors.append(f"{rel}: escrita no nível do workflow vaza para todos os jobs: {', '.join(sorted(writes(top)))}")
    for name, job in (wf.get("jobs") or {}).items():
        own = job.get("permissions")
        effective = own if own is not None else top
        if uses_test_runner_with_token(job) and "checks" not in writes(effective) and "*" not in writes(effective):
            errors.append(f"{rel}: job '{name}' publica check run (unity-test-runner + githubToken) sem checks: write")

if errors:
    print("== permissões dos workflows: FALHOU ==")
    for e in errors:
        print("  ERRO:", e)
    sys.exit(1)
print("permissões dos workflows: OK (leitura no topo, escrita só por job, checks: write onde há check run)")
