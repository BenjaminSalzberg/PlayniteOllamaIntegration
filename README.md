# Playnite Ollama Integration

A [Playnite](https://playnite.link) plugin that connects your game library to a local [Ollama](https://ollama.com) instance — whether running on your PC, a NAS, or any machine on your network — giving you AI-powered game information, descriptions, and chat directly inside Playnite.

---

## Features

### Skills
Skills are the core concept of this plugin. Each skill is an action that appears in the right-click menu on any game, and sends a prompt to your Ollama instance. There are two types:

| Mode | Behaviour |
|---|---|
| **Chat** | Opens a chat window, optionally with a pre-filled opening message. You can continue the conversation freely. |
| **OneShot** | Silently sends a single prompt and writes the result to a chosen target — no window needed. |

OneShot skills can write their output to:
- **Dialog** — a pop-up message box
- **Description** — overwrites the game's Description field in Playnite
- **Notes** — overwrites the game's Notes field in Playnite
- **Clipboard** — copies the result to your clipboard

### Built-in Skills
The following skills are included out of the box and cannot be deleted (but can be edited):

| Skill | Mode | Output |
|---|---|---|
| Chat about this game | Chat | — |
| Generate Description | OneShot | Description |

### Default Skills
These skills are included as a starting point and can be freely edited or deleted:

| Skill | Mode | Output |
|---|---|---|
| Tips & Tricks | Chat | — |
| Find Similar Games | OneShot | Dialog |
| Append Review Note | OneShot | Notes |

---

## Accessing Skills

Right-click any game in your library to find all skills under the **Ollama** submenu:

```
Right-click game → Ollama → <Skill Name>
```

A general-purpose chat window with no game context is available from the main menu:

```
Main Menu → Extensions → Ollama → Open Ollama Chat (no game context)
```

---

## Prompt Templates

When creating or editing a skill, the **Prompt Template** field supports placeholders that are automatically filled in with the selected game's data at runtime:

| Placeholder | Value |
|---|---|
| `{game.Name}` | Game title |
| `{game.Genres}` | Comma-separated genres |
| `{game.Platforms}` | Comma-separated platforms |
| `{game.Tags}` | Comma-separated tags |
| `{game.ReleaseYear}` | Release year, or `unknown` |
| `{game.Description}` | Existing description text |

Example:
```
Suggest 5 games similar to "{game.Name}" (Genres: {game.Genres}). Plain text only.
```

For **Chat** skills, leaving the Prompt Template empty opens the chat window with no opening message — useful when you want to ask your own question.

---

## Configuration

Open the plugin settings via:
```
Main Menu → Add-ons (F9) → Extensions → Ollama Integration → Settings
```

| Setting | Description |
|---|---|
| **Ollama Base URL** | The URL of your Ollama instance, e.g. `http://192.168.1.50:11434` |
| **Test Connection** | Checks connectivity and populates the model dropdown |
| **Model** | The Ollama model to use, e.g. `llama3`, `mistral`, `gemma3` |
| **Global System Prompt** | The default system prompt sent with every request unless a skill overrides it |
| **Stream Responses** | When enabled, chat responses appear token-by-token as they are generated |

### Connecting to a NAS or Remote Machine
Set the **Ollama Base URL** to the IP or hostname of the machine running Ollama, e.g.:
```
http://192.168.1.100:11434
http://mynas.local:11434
```

Make sure Ollama on that machine is bound to all interfaces, not just localhost. Set the environment variable on the host:
```
OLLAMA_HOST=0.0.0.0
```

---

## Managing Skills

Skills are managed from the settings panel under the **Skills** section.

| Button | Action |
|---|---|
| **＋ Add** | Create a new skill |
| **✎ Edit** | Edit the selected skill |
| **✕ Remove** | Delete the selected skill (built-in skills cannot be deleted) |
| **↑ / ↓** | Reorder skills (controls menu order) |

When editing a skill:

| Field | Description |
|---|---|
| **Skill Name** | Display name shown in the settings list |
| **Menu Description** | Text shown in the right-click game menu |
| **Menu Section** | Submenu grouping, e.g. `Ollama` or `Ollama\|Info` |
| **Mode** | `Chat` or `OneShot` |
| **Output Target** | Where OneShot results go (Dialog / Description / Notes / Clipboard) |
| **System Prompt Override** | Overrides the global system prompt for this skill only. Leave empty to use the global one. |
| **Prompt Template** | The message sent to the model. Supports `{game.X}` placeholders. |

---

## Building from Source

**Requirements:**
- Visual Studio 2022
- .NET Framework 4.6.2 Targeting Pack (install via Visual Studio Installer → Individual Components)

```bash
git clone https://github.com/you/playnite-ollama
cd playnite-ollama
dotnet build
```

Building automatically copies the plugin to `%APPDATA%\Playnite\Extensions\OllamaIntegration`. Restart Playnite to load the updated plugin.

---

## License

MIT — see [LICENSE](LICENSE).