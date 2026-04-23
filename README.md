# Git Sprout

CLI helper para git worktrees. Executável: `gsprout`.

## Uso

```
gsprout                    # cria um worktree (pergunta o nome da branch)
gsprout remove <branch>    # remove worktree + deleta a branch local
gsprout update             # dentro do worktree, atualiza usando branch de origem inferida
gsprout update <branch> <source-branch> # atualiza worktree aplicando mudancas da branch de origem
gsprout finish <path>      # finaliza worktree: merge bidirecional + push
```

Regras:
- Worktree criado como pasta irmã: `{repo}-{branch}` (ex: `weather-api` + `feature-x` → `weather-api-feature-x`)
- Se a branch existe localmente → checkout
- Se existe só no `origin` → cria tracking branch
- Se não existe → cria a partir de `main`/`master` (pergunta se ambas existirem ou nenhuma)
- `remove` com alterações não commitadas → pede confirmação `y/N`
- `update` exige worktree limpo e executa `git pull --rebase origin <source-branch>` dentro do worktree
- `update` sem argumentos tenta inferir a branch de origem por `origin/HEAD` (fallback: `main`, depois `master`)

### Comando `finish`

O comando `finish` finaliza o desenvolvimento em um worktree de forma segura:

1. **Valida pré-requisitos**:
   - Worktree deve existir
   - Não pode ser executado de dentro do worktree
   - Worktree deve estar limpo (sem alterações não commitadas)

2. **Merge bidirecional**:
   - Faz fetch da branch de origem (inferida automaticamente)
   - Merge da origem → worktree
   - Merge do worktree → origem

3. **Limpeza**:
   - Remove worktree
   - Deleta branch local
   - Deleta diretório

4. **Push**:
   - Faz push da branch de origem para `origin`

**Uso:**
```bash
# Dentro do repositório principal (não dentro do worktree)
gsprout finish /caminho/para/worktree
# ou simplesmente
gsprout finish ../repo-feature-x
```

**Se ocorrer conflito de merge:**
- Merge é abortado automaticamente
- Worktree, branch e diretório são mantidos
- Branch de origem é restaurada ao estado anterior

## Build (self-contained exe)

Windows:
```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Linux:
```bash
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

macOS (Apple Silicon):
```bash
dotnet publish -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

O binário `gsprout` (ou `gsprout.exe`) ficará em `bin/Release/net9.0/<RID>/publish/`.
Copie para uma pasta no seu `PATH` (ex: `~/.local/bin` ou `C:\Tools`).
