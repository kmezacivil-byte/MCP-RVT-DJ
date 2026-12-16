# Conectar MCP-RVT-DJ con tu IA

El servidor es **MCP estándar**: cualquier cliente que hable MCP sirve. Hay dos formas de conectarse.

| Forma | Cómo | Para |
|---|---|---|
| **Puente (stdio)** | El cliente lanza `DjRevitMcpBridge.exe`, que habla con Revit | Claude Desktop, Gemini CLI, Cursor, VS Code, Codex |
| **HTTP local** | `http://127.0.0.1:5003/mcp` con `Authorization: Bearer <token>` | Claude Code y clientes MCP con HTTP y cabeceras |

El token está en `%LOCALAPPDATA%\DigitalJump-RevitMCP\token.txt` (lo crea el add-in al abrir Revit).

## Registro automático

```powershell
DjRevitMcpBridge.exe --list           # clientes detectados
DjRevitMcpBridge.exe --install all    # registra "digital-jump-revit" en los detectados
DjRevitMcpBridge.exe --uninstall all
```

Reinicia el cliente después de registrar y deja Revit abierto con un proyecto cargado.

## Por cliente

- **Claude Code**: `claude mcp add digital-jump-revit -- "<ruta>\DjRevitMcpBridge.exe"`, o por HTTP:
  `claude mcp add --transport http digital-jump-revit http://127.0.0.1:5003/mcp --header "Authorization: Bearer <token>"`
- **Claude Desktop / Cursor / Gemini CLI**: `{"mcpServers": {"digital-jump-revit": {"command": "<ruta>\DjRevitMcpBridge.exe", "args": []}}}`
- **VS Code (Copilot)**: `%APPDATA%\Code\User\mcp.json` con `{"servers": {"digital-jump-revit": {"type": "stdio", "command": "<ruta>\DjRevitMcpBridge.exe", "args": []}}}`
- **Codex CLI**: bloque `[mcp_servers.digital-jump-revit]` en `~/.codex/config.toml`.

## Prueba

Pide: *«Dame el resumen del proyecto»* o *«crea un muro de 5 m en el primer nivel»*.

## ChatGPT y servicios web

ChatGPT no llega a `localhost`. Esta edición no incluye túnel ni acceso remoto: solo funciona con clientes que corren en tu computadora.
