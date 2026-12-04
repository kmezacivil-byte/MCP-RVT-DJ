# MCP-RVT-DJ · MCP Revit de solo lectura

Servidor **MCP (Model Context Protocol)** de **Digital Jump** que vive dentro de Autodesk Revit (**2021 a 2027**) y deja que una IA compatible con MCP (Claude, Gemini, Cursor, VS Code, Codex…) **lea** un modelo: niveles, vistas, elementos, parámetros, cantidades y choques.

> Tecnología aplicada a infraestructura y construcción.

- **Solo lectura.** Ninguna herramienta modifica el modelo ni guarda archivos. Lo que escribe se descarta en el registro de herramientas y vuelve a comprobarse al ejecutar.
- **Sin cuenta.** No hay inicio de sesión ni registro: instala, abre Revit y conecta.
- **Local.** El servidor escucha solo en `127.0.0.1:5003`. Nada sale de tu computadora.

```
Claude / Gemini / Cursor / VS Code ──stdio──▶ DjRevitMcpBridge.exe ──HTTP local──▶ Add-in (servidor MCP :5003) ──▶ API de Revit
```

## Herramientas (21)

| Grupo | Herramientas |
|---|---|
| Proyecto | `ping`, `get_project_info`, `get_model_statistics`, `get_categories`, `get_levels` |
| Vistas y planos | `get_views`, `get_view_info`, `get_view_elements`, `get_sheets`, `capture_view` |
| Elementos | `get_elements_by_category`, `filter_elements`, `get_element_properties`, `get_selection`, `get_family_geometry` |
| Familias y tipos | `get_families`, `get_system_types`, `get_mep_types` |
| Espacios y cantidades | `get_rooms`, `get_material_quantities` |
| Coordinación | `detect_clashes` |

`capture_view` guarda un PNG temporal para devolverlo como imagen a la IA; es lo único que toca el disco.

## Instalación

1. Compila para tu versión de Revit (ver abajo) y copia `plugin/build-output-<año>/DjRevitMcp.dll`.
2. Copia `plugin/DjRevitMcp.addin` a `%ProgramData%\Autodesk\Revit\Addins\<año>\` y edita la ruta de `<Assembly>`.
3. Abre Revit: aparece la pestaña **Digital Jump ▸ MCP Revit ▸ Estado MCP**.
4. Registra el puente en tu cliente: `DjRevitMcpBridge.exe --install all` (detecta Claude Desktop, Gemini CLI, Cursor, VS Code y Codex).

Guía por cliente: [`docs/CLIENTES.md`](docs/CLIENTES.md).

## Compilar

Requiere .NET SDK. La API de Revit se toma de la instalación local o, si no existe, de NuGet.

```powershell
dotnet build plugin/DjRevitMcp.csproj -c Release "-p:RevitVersion=2025"   # 2021 … 2027
dotnet build bridge/DjRevitMcpBridge.csproj -c Release -o bridge/build-output
```

`plugin/empaquetar.bat <año>` genera además el instalador (requiere Inno Setup 6).

## Seguridad

El servidor solo acepta conexiones locales y exige un token aleatorio que genera el add-in en `%LOCALAPPDATA%\DigitalJump-RevitMCP\token.txt`. El puente lo lee solo; sirve para que una página web abierta en tu navegador no pueda consultar el modelo. No es una cuenta ni un inicio de sesión.

## Estructura

- `plugin/` · add-in de Revit (C#): servidor MCP, herramientas de lectura y ventana de estado con la marca Digital Jump.
- `bridge/` · puente stdio ⇄ HTTP y registro automático en clientes MCP.
- `docs/` · conexión por cliente.

---

Digital Jump · [digitaljump.lat](https://digitaljump.lat)
