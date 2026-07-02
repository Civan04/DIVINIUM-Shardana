# Main Menu Play Mode Checklist

## Controller and Keyboard

- Start from `Assets/Scenes/MainMenu.unity` in Play Mode.
- Press any keyboard key and confirm the menu opens from the splash.
- Navigate all main menu buttons with keyboard arrows/WASD and confirm/cancel inputs.
- Navigate all main menu buttons with a connected controller d-pad/left stick and confirm/cancel buttons.
- Open Settings, move across every settings category, and confirm focus never disappears.
- Start a keyboard rebind, cancel it, then try assigning a duplicate key and verify the conflict message plus error sound.
- Start a controller rebind, cancel it, then try assigning a duplicate controller button and verify the conflict message plus error sound.

## Save Slots

- Choose New Game, select an empty slot, confirm, and verify a JSON save appears under `Application.persistentDataPath/SaveSlots`.
- Return to the menu, verify Continue and Load Game are enabled.
- Choose New Game on a filled slot and verify the overwrite confirmation appears.
- Choose Continue and verify it loads the most recently saved slot.
- Open Load Game and verify each filled slot displays location, progress, playtime, and timestamp.

## Audio

- In Settings > Audio, change master/music/SFX values and apply.
- On Linux with PulseAudio/PipeWire, cycle Output Device and verify real sinks appear when `pactl` is available.
- Apply a non-default output device and verify the Unity process audio moves to that sink.
- Trigger a binding conflict and verify `error_001.wav` is used instead of the back sound.

## Layouts

- Test 1920x1080 fullscreen or Game view 16:9.
- Test 3440x1440 or another ultrawide aspect ratio.
- Test 1280x720.
- Test 1024x576.
- In each layout: splash, main menu, load/new slot menu, settings hub, each settings page, display confirmation dialog, unsaved changes dialog, and credits must fit without overlapping text.

## Display Settings

- Change resolution or screen mode, apply, and verify the confirmation timer appears.
- Let the timer expire and verify display settings revert.
- Change resolution again, keep the settings, and verify the dirty state clears.
