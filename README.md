# MacroDeck
<div align="center">
    <img src="screenshots/Screenshot1.png" width="700px">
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
- **Use several pads.** Each pad gets its own tab. Drag the tabs to sort them.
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
1. Go to the [download page](https://github.com/StriK3FoRC3/MacroDeck/releases) and download the file `MacroDeck-v0.1.2-Portable-win-x64.zip`.
2. Right-click the file and choose **Extract All**. Pick a normal folder, for example in Documents.
3. Open the new folder and double-click **MacroDeck**.

Windows may show a blue warning, because the app is new and not signed. If you trust it, click **More info**, then **Run anyway**.

## How do I use it?

### Add your pad

MacroDeck has to know your pad first: which keys it has and where they sit. This picture of your pad is called a **layout**. You do this once for every pad.

Click the **+** at the top, next to the tabs. An empty page opens with two buttons.

<div align="center">
    <img src="screenshots/Screenshot3.png" width="700px">
</div>

You have three ways to get a layout:

| Way | Best for | Button |
|---|---|---|
| **1. Record it** | Any macro pad. You press the keys and MacroDeck draws them. | **Create Layout** |
| **2. Import a MacroDeck file** | Someone with the same pad gave you their layout file. | **Import Layout** |
| **3. Import from Keyboard Layout Editor** | Normal keyboards, and pads that have a layout on that website. | **Import Layout** |

#### Way 1: Record it

1. Click **Create Layout**.
2. Type a name for your pad and click **Start recording**.
3. Press the top left key of your pad. This first key tells MacroDeck which device is your pad. Other keyboards are ignored from now on.
4. Press the other keys of the first row, one by one, from left to right. Every key shows up in the picture.
5. Click **New row**. Then press the keys of the next row, again from left to right.
6. Do that for every row.
7. Click **Finish layout**.

<div align="center">
    <img src="screenshots/Screenshot4.png" width="600px">
</div>

| Your pad has | What you do |
|---|---|
| A wide key, as wide as two keys | Press it three times in a row. |
| A tall key, two rows high | Press it in the upper row. Press it again at the same spot in the row below. |
| A gap where no key is | Click **Skip space**. |
| A key that sends nothing, like Fn | Click **Add Fn**. It shows in the picture but cannot get a job. |

- Made a mistake? Click **Undo**. **Restart recording** starts from zero.
- Faster without the mouse: press the first key of a new row twice. That starts the new row too.
- The window has to be in front while you press the keys.
- Media keys like play, mute or volume can be recorded too.

#### Way 2: Import a MacroDeck layout file

Use this when someone with the same pad already made a layout. They save it with **Export layout** (see the table further down) and send you the file.

1. Click **Import Layout**.
2. Click **Choose file** and pick the file. The picture of the pad appears.
3. Connect it to your pad: click the gear at the top right, click **Select USB Device**, then press any key on your pad.

The file only holds the picture of the pad. It does not hold jobs.

#### Way 3: Import from Keyboard Layout Editor

[Keyboard Layout Editor](https://www.keyboard-layout-editor.com/) is a free website where people draw keyboards. It has ready-made layouts for common keyboards.

1. Click **Import Layout**. The button **Open KLE** opens the website.
2. Pick one of these:
   - On the website, choose **Download JSON**. Then click **Choose file** in MacroDeck and pick that file.
   - Or copy the link of the layout on the website, paste it into the box in MacroDeck and click **Import**.
3. Connect it to your keyboard: click the gear at the top right, click **Select USB Device**, then press any key on it.

- MacroDeck finds the keys by what is written on them, like A, F1 or Esc. Keys with other texts show in the picture but do not react. For a macro pad, recording works better.
- Slanted keys and keys with odd shapes are not supported.

#### Change a pad later

Click the gear at the top right of the pad page.

<div align="center">
    <img src="screenshots/Screenshot5.png" width="700px">
</div>

| Button | What it does |
|---|---|
| **Select USB Device** | Connects this layout to a pad. Click it, then press any key on the pad. Use it after an import, on a new PC, or when the pad is plugged in but shows as disconnected. |
| **Rename device** | Changes the name of the pad. |
| **Recreate Layout** | Records the layout again. Jobs of keys that are still there are kept. |
| **Import layout** | Adds one more pad from a file or a link. It does not change the pad you are looking at. |
| **Export layout** | Saves the picture of this pad as a file, to share it or to keep it. |
| **Remove device** | Deletes this pad and all its jobs. MacroDeck asks first. |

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
    <img src="screenshots/Screenshot2.png" width="700px">
</div>

1. Open the **Macros** tab at the top. Small tabs only show an icon. Point at one to see its name.
2. Click **Record**.
3. Do your key presses and clicks. This works in other programs too.
4. Stop the recording and click **Save**.

Mouse movement is not recorded. You can change every pause, delete steps, undo and redo. To use a macro, give a key the job **Macro** and pick it. Press the key again while the macro is playing to stop it.

### Good to have: pause and tray
- **Pause mappings** switches all keys back to normal. Click **Resume mappings** to turn them on again.
- With **Close to tray** turned on in **Settings** (the gear at the top left), closing the window does not stop the app. It keeps working next to the clock.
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

### My pad stopped working after I plugged it in again
- The driver only accepts the first 10 keyboard connections after Windows starts. This is a limit of the driver, your pad is not broken.
- One pad, keyboard or mouse often counts as 2, and every time you plug it in again counts too.
- When all 10 are used, the driver blocks every new one. MacroDeck then shows a red **Restart Windows** warning. Click **Why?** below it to read more.
- To fix it, restart Windows. Use **Restart**, not **Shut down**. Plugging the pad in again does not help.

## Good to know
- Programs that were opened "as administrator" may ignore the keys MacroDeck presses.
- MacroDeck does not go online by itself. Only when you import a layout from a web link does it download that one layout.
- MacroDeck has to see your key presses to know when a pad key is pressed. It only saves what you record into a macro yourself.
- Antivirus programs sometimes warn about apps that read the keyboard. That is expected for an app like this.
- A pad can have up to 256 keys.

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
