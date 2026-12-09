#!/usr/bin/env python3
"""Política de autoria de arte do CCChaos.

A arte final é criada pessoalmente pelo proprietário do projeto. Este módulo
existe para impedir que scripts históricos de desenho procedural sobrescrevam
esses arquivos por acidente.

Ferramentas de validação, importação, catalogação e preview podem ler as
texturas livremente. Somente os geradores artísticos chamam
``require_owner_art_authorization`` e, sem autorização explícita do proprietário,
eles encerram antes de qualquer escrita.
"""
from __future__ import annotations

import os
import sys

AUTHORIZATION_ENV = "CCCHAOS_OWNER_ART_GENERATION"


def require_owner_art_authorization(script: str) -> None:
    """Aborta a geração artística salvo autorização explícita do proprietário."""
    if os.environ.get(AUTHORIZATION_ENV) == "1":
        return

    print(
        f"{script}: geração de arte bloqueada pela política de autoria do CCChaos.\n"
        "As artes finais são criadas pelo proprietário. Este script não pode "
        "redesenhar, recolorir, reamostrar ou regenerar automaticamente os "
        "atlas existentes.\n"
        f"Somente o proprietário pode autorizar a execução definindo "
        f"{AUTHORIZATION_ENV}=1 conscientemente.",
        file=sys.stderr,
    )
    raise SystemExit(2)
