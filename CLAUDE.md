# Base de Datos de Inventario

Base de datos SQL Server dockerizada para gestionar productos, categorías y movimientos de inventario, lista para que una API REST en .NET la consuma.

## Critical rules

1. Read `docs/brief.md` before anything else: it is what the owner agreed to.
2. Work on `develop`; `main` is stable. Never force-push.
3. Several agents build features at the same time: stay inside your feature, never bind a fixed
   port in tests, and keep shared files (routes, menus, design tokens) small and additive.
4. Every feature brings its own tests, and the `validate` command must pass before it is done.
5. Decisions for the owner (in the brief) follow the assumed answer, kept in one obvious place.
6. Conventional Commits. No secrets in git.
