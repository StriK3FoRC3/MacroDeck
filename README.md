# MacroDeck
<div align="center">
    <img src="Screenshot1.png" width="700px">
</div>

⚠️Disclaimer⚠️: This app was created with the help of Claude. 
If you don't like vibe coded programs, don't use it. Please report any bugs you find, and feel free to suggest new features.
<br/>
<br/>
<br/>

MacroDeck turns a macro pad or a spare keyboard into your own set of shortcut buttons. Every key can get a job: a shortcut, a program, a macro, a text and more. Your normal keyboard stays as it is.<br>
any issues? contact me on [Discord](https://discord.com/users/687223692664504350)<br>

> This is an early test version. Some things may not work right yet.

> MacroDeck is a hobby project. It is not connected to any keyboard or macro pad maker.

## What can it do?
- **Give every key a job.** Each key of your pad can do its own thing. See the table below.
- **Only your pad triggers things.** Other keyboards are left alone, even when they send the same keys.
- **Show your pad as a picture.** Click a key in the picture to change it.
- **Record macros.** A macro is a series of key presses and mouse clicks, played back with one key. You can edit every step and every pause.
- **Hold a key down for you.** Press once to hold, press again to let go (Hold key).
- **Use profiles.** Keep several sets of jobs for the same pad and switch with one click.
- **Use several pads.** Each pad gets its own tab.
- **Add your own pictures.** Put your own icons on keys.
- **Switch speaker or microphone.** One key can switch the Windows speaker or microphone.
- **Fix double presses.** A filter stops worn keys from pressing twice by mistake (double-press filter).
- **Look the way you like.** Choose your own accent color and text size.
- **Keep backups.** MacroDeck makes backups of your settings by itself. You can export and restore them.
- **Take it anywhere.** No installer needed. Everything stays in one folder.

## What do I need?
- A PC with Windows 10 or 11 (64-bit)
- A macro pad or a second keyboard that Windows sees as a keyboard. Every key on it must send its own key. If two keys send the same thing, MacroDeck cannot tell them apart.

Nothing else has to be installed.

## How do I install it?
1. Go to the [download page](https://github.com/StriK3FoRC3/MacroDeck/releases) and download the file `MacroDeck-v0.1.0-Portable-win-x64.zip`.
2. Right-click the file and choose **Extract All**. Pick a normal folder, for example in Documents.
3. Open the new folder and double-click **MacroDeck**.

Windows may show a blue warning, because the app is new and not signed. If you trust it, click **More info**, then **Run anyway**.

## How do I use it?

### Add your pad
1. Click the **+** at the top, next to the tabs. An empty page for your pad opens.
2. Click **Create Layout**. Type a name and click **Start recording**.
3. Press the keys of your pad row by row, from left to right. The first key you press tells MacroDeck which device is your pad.
4. To start the next row, press its first key twice, or click **New row**.
5. Click **Finish layout**.

Tips for this window:
- Wide key: press it three times.
- Tall key: press it again in the row below.
- Gap between keys: click **Skip space**.
- Made a mistake: click **Undo**.

### Give a key a job
1. Click a key in the picture.
2. Pick a job from the list.
3. Fill in what it asks for and click **Save**.

To clear a key again, click **Remove assignment**.

| Job | What it does |
|---|---|
| **Default** | The key does what it normally does. |
| **Keyboard function** | Presses a key or a shortcut for you, for example Ctrl+C or Win+E. |
| **Mouse function** | Does a mouse action, for example a click. |
| **Macro** | Plays a macro you recorded, or holds a key down for you. |
| **Start Program** | Opens a program or a file. |
| **Media key** | Play, pause, next song, volume and so on. |
| **Audio device** | Switches the Windows speaker or microphone. |
| **Paste Text** | Pastes a text you saved, up to 4,000 characters. |
| **Disable** | Turns the key off. Needs driver mode (see below). |

### Macros
<div align="center">
    <img src="Screenshot2.png" width="700px">
</div>

1. Open the **Macros** tab.
2. Click **Record**.
3. Do your key presses and clicks. This works in other programs too.
4. Stop the recording and click **Save**.

Mouse movement is not recorded. You can change every pause, delete steps, undo and redo. To use a macro, give a key the job **Macro** and pick it. Press the key again while the macro is playing to stop it.

### Good to have: pause and tray
- **Pause mappings** switches all keys back to normal. Click **Resume mappings** to turn them on again.
- With **Close to tray** turned on in **Settings**, closing the window does not stop the app. It keeps working next to the clock.
- Double-click the icon there to open it again.
- To really close it, right-click the icon and choose **Exit**.

### What is in Settings?

| Part of Settings | What you can do there |
|---|---|
| **Appearance** | Accent color, size of the text, info shown when you point at a key |
| **General** | Start with Windows, start minimized, close to tray, turn macros on or off |
| **Backups** | Automatic backups, how many to keep, export and restore everything |
| **Notifications** | Choose which messages Windows shows you |
| **Typing** | The double-press filter |
| **Device driver** | The optional driver mode |

## What is driver mode?
- Normally Windows still gets the key press too. For example, a pad key that sends the number 7 runs your job and also types a 7.
- That is fine for pads that send keys you never use, like F13 to F24.
- Driver mode hides the keys you gave a job from Windows. Then only your job happens.
- Driver mode is optional. MacroDeck works without it.
- It uses a small driver called Interception, made by another developer. The driver comes with the download but is not installed by itself.

How to turn it on:
1. Open **Settings**, go to **Device driver** and click **Install optional driver**. Windows asks for permission.
2. If driver mode does not become available, restart Windows.
3. Click **Enable driver mode**.

Things to know:
- The driver sits between all your keyboards and Windows. Only install it if you are fine with that.
- MacroDeck checks that the installer file is the original one before it runs it.
- Media keys like play or volume cannot be hidden by it.
- Some anti-cheat tools of online games may not accept a driver like this. If you play such games, it is better to leave it off.
- To remove it, click **Uninstall optional driver** in the same place, then restart Windows.

## Good to know
- Programs that were opened "as administrator" may ignore the keys MacroDeck presses.
- MacroDeck does not go online by itself. Only when you import a layout from a web link does it download that one layout.
- MacroDeck has to see your key presses to know when a pad key is pressed. It only saves what you record into a macro yourself.
- Antivirus programs sometimes warn about apps that read the keyboard. That is expected for an app like this.
- A pad can have up to 256 keys.
- Already have a layout file? Click the gear at the top right of the pad page and choose **Import layout**. Layouts from keyboard-layout-editor.com work too.

## Where are my settings?
Everything is saved in the file `MacroDeck.json` in the same folder as the app. Backups are in that folder too.

To move MacroDeck to another PC, copy the whole folder. Nothing is stored somewhere else, except the small Windows entry for **Start with Windows** if you turn that on.

## How do I remove it?
1. If you installed the driver: go to **Settings**, **Device driver**, and click **Uninstall optional driver**. Then restart Windows.
2. Turn off **Start with Windows** in **Settings**.
3. Right-click the icon next to the clock and choose **Exit**.
4. Delete the MacroDeck folder.

## Found a problem?
Contact me on [Discord](https://discord.com/users/687223692664504350) or [report it here](https://github.com/StriK3FoRC3/MacroDeck/issues).

## For developers
How it works and how to build it is in [TECHNICAL.md](TECHNICAL.md).

## License
- MacroDeck is free for personal and other noncommercial use. See [LICENSE.txt](LICENSE.txt) (PolyForm Noncommercial License 1.0.0).
- The optional driver is made by someone else and has its own license. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
