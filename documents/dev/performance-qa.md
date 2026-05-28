# Performance QA

## Runtime Target

- The game now sets `QualitySettings.vSyncCount = 0` and `Application.targetFrameRate = 60` from `GameManager`.
- Unity's mobile frame pacing guidance uses `Application.targetFrameRate`; when VSync is active on platforms that honor it, `targetFrameRate` can be ignored, so vSync is explicitly disabled at runtime.
- This does not prove 60fps on Android hardware. It only ensures the app is configured to request a 60fps cap instead of leaving the frame target undefined.

## Android 60fps Verification Gate

- Build an Android development build with profiler support.
- Test at least one low/mid device and one current device in portrait.
- Run the map, first battle, cascade-heavy match, special gem activation, reward screen, and game-over screen.
- Pass condition: sustained frame time stays at or below 16.7ms during normal play, with no repeated spikes above 33.3ms during cascades or reward transitions.
- Record device model, Android version, build commit, average FPS, worst observed frame spike, and whether thermal throttling appeared after 10 minutes.

## References

- Unity `Application.targetFrameRate`: https://docs.unity3d.com/ScriptReference/Application-targetFrameRate.html
- Unity `QualitySettings.vSyncCount`: https://docs.unity.cn/ScriptReference/QualitySettings-vSyncCount.html
