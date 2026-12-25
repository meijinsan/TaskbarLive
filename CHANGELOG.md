# Taskbar Live changelog

## [1.3.0](https://github.com/meijinsan/TaskbarLive/releases/tag/v1.3.0) · 2026-12-25

- Added an optional `TaskbarLive-With-YouTube.zip` download with the Windows app and all helper files for Chrome, Edge and Firefox. The standalone EXE still works on its own.
- The optional YouTube helper reads consecutive native messages through one reader and pauses polling in hidden tabs. Playback events keep background songs recognized.
- Settings saves keep the previous copy in `settings.txt.bak`. Taskbar Live can recover from that copy and protects unreadable files from being overwritten with defaults.
- The crash dialog points to a local diagnostic log for the latest failure. The log omits media details and local file paths.
- The tray menu offers **Start with Windows** for the current Windows account. It starts off and can be turned off again from the same menu.

## [1.2.0](https://github.com/meijinsan/TaskbarLive/releases/tag/v1.2.0) · 2026-12-22

- Added the **Podcast** special stage for one or two idols. The camera switches between close-ups and a split screen. A solo guest joins pixel Joe Rogan. In a duo, the first idol hosts.
- Added **Pocket Step** at Performance level 3. The double-time microphone dance fits 32 counts into 16 beats.
- Added a separate color for the second lightstick. Choose **Use outfit color** to match it to clothing again.
- **Dance → Auto** shuffles unlocked dances every 32 beats. **Stance → Auto** changes every eight beats. Each list plays through before reshuffling. Automatic instrument selection still follows the audio.
- Equipping Podcast saves stage preferences in a newer format. Back up `%LOCALAPPDATA%\TaskbarLive` before updating if you might return to an older version.

## [1.1.0](https://github.com/meijinsan/TaskbarLive/releases/tag/v1.1.0) · 2026-12-22

- Added dual lightsticks with five models and a 32-beat wotagei routine, five Kao outfits, and a choice of playing hand for guitar, bass, banjo and violin.
- Added guitar spins and lifts, small amps for guitarists and bassists, drumstick twirls and smoother crowd waves.
- Performers walk between the Three Islands platforms. Seated performers have improved shoulder and elbow poses.
- Updated the progress format while retaining existing lineups, Fan Points and model purchases.

## [1.0.1](https://github.com/meijinsan/TaskbarLive/releases/tag/v1.0.1) · 2026-12-20

- Sustained audio on the default Windows output earns fans and Fan Points while the stage is visible, even without track information. Silence, a hidden stage and the silent demo pause earnings.
- The optional YouTube helper labels recognized songs in Backstage. Rewards work independently of the helper.
- The updated executable turns the piano, twin synth and keytar toward the performer in every stage position and aligns the hands with the keys. The [updated source](https://github.com/meijinsan/TaskbarLive/tree/217c08bb240d1e3ff166f138a34d5209707a226a) includes this fix and the trailer. The original release tag predates the fix.
