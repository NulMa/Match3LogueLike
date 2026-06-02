# Unity MCP PlayMode Evidence

Generated: 2026-06-02 13:22:26 +09:00
Status: failed
Tests: Match3.Tests.BoardInputRecoverySmokeTests, Match3.Tests.GemVisualReadabilityTests, Match3.Tests.GeneratedBattleUiSmokeTests

## Summary

```json
{
    "job_id":  "8acb3eb971d445f7a02b8a8e0f7440cb",
    "status":  "failed",
    "mode":  "PlayMode",
    "started_unix_ms":  1780374140002,
    "finished_unix_ms":  1780374146085,
    "last_update_unix_ms":  1780374146085,
    "progress":  {
                     "completed":  15,
                     "total":  15,
                     "current_test_full_name":  null,
                     "current_test_started_unix_ms":  1780374145535,
                     "last_finished_test_full_name":  "Match3.Tests.GeneratedBattleUiSmokeTests.RuntimeFeedbackSingletonsClearOwnerWhenDestroyed",
                     "last_finished_unix_ms":  1780374146044,
                     "stuck_suspected":  false,
                     "editor_is_focused":  false,
                     "blocked_reason":  null,
                     "failures_so_far":  [
                                             {
                                                 "full_name":  "Match3.Tests.BoardInputRecoverySmokeTests.PortraitViewportFitRaisesBoardOnlyWhenBottomMarginIsTooTight",
                                                 "message":  "  Expected: -3.79500008f +/- 0.00100000005f\r\n  But was:  -3.61499977f\r\n"
                                             }
                                         ],
                     "failures_capped":  false
                 },
    "error":  null,
    "result":  null
}
```

## Details

Unity MCP PlayMode test job 8acb3eb971d445f7a02b8a8e0f7440cb finished.

## Transcript

SEND {"method":"initialize","params":{"clientInfo":{"version":"1","name":"match3-mcp-playmode-runner"},"protocolVersion":"2024-11-05","capabilities":{}},"id":1,"jsonrpc":"2.0"}
OUT {"jsonrpc":"2.0","id":1,"result":{"protocolVersion":"2024-11-05","capabilities":{"experimental":{},"logging":{},"prompts":{"listChanged":false},"resources":{"subscribe":false,"listChanged":false},"tools":{"listChanged":true},"extensions":{"io.modelcontextprotocol/ui":{}}},"serverInfo":{"name":"mcp-for-unity-server","version":"3.3.1"},"instructions":"\nThis server provides tools to interact with the Unity Game Engine Editor.\n\nCustom tools are registered as standard tools when Unity connects. No project-scoped custom tools resource is available.\n\nTargeting Unity instances:\n- Use the resource mcpforunity://instances to list active Unity sessions (Name@hash).\n- When multiple instances are connected, call set_active_instance with the exact Name@hash before using tools/resources to pin routing for the whole session. The server will error if multiple are connected and no active instance is set.\n- Alternatively, pass unity_instance as a parameter on any individual tool call to route just that call (e.g. unity_instance=\"MyGame@abc123\", unity_instance=\"abc\" for a hash prefix, or unity_instance=\"6401\" for a port number in stdio mode). This does not change the session default.\n\nImportant Workflows:\n\nResources vs Tools:\n- Use RESOURCES to read editor state (editor_state, project_info, project_tags, tests, etc)\n- Use TOOLS to perform actions and mutations (manage_editor for play mode control, tag/layer management, etc)\n- Always check related resources before modifying the engine state with tools\n\nScript Management:\n- After creating or modifying scripts (by your own tools or the `manage_script` tool) use `read_console` to check for compilation errors before proceeding\n- Only after successful compilation can new components/types be used\n- You can poll the `editor_state` resource's `isCompiling` field to check if the domain reload is complete\n\nScene Setup:\n- Always include a Camera and main Light (Directional Light) in new scenes\n- Create prefabs with `manage_asset` for reusable GameObjects\n- Use `manage_scene` to load, save, and query scene information\n\nPath Conventions:\n- Unless specified otherwise, all paths are relative to the project's `Assets/` folder\n- Use forward slashes (/) in paths for cross-platform compatibility\n\nConsole Monitoring:\n- Check `read_console` regularly to catch errors, warnings, and compilation status\n- Filter by log type (Error, Warning, Log) to focus on specific issues\n\nMenu Items:\n- Use `execute_menu_item` when you have read the menu items resource\n- This lets you interact with Unity's menu system and third-party tools\n\nUnity API Verification (requires 'docs' tool group):\n- When the 'docs' tool group is active, use `unity_reflect` and `unity_docs` to verify Unity API details before answering questions or writing C# code. LLM training data frequently contains incorrect, outdated, or hallucinated Unity APIs.\n- BEFORE answering Unity API questions: search the project's assets (`manage_asset`) and reflect the API (`unity_reflect`) to verify. Do NOT rely on training data alone.\n- Common hallucination areas: shaders and materials (always search assets for actual shader names), package-specific APIs (Input System, Cinemachine, ProBuilder, NavMesh, URP/HDRP), and APIs that changed between Unity versions.\n- Workflow: `unity_reflect search` → `unity_reflect get_type` → `unity_reflect get_member` → `unity_docs get_doc` (if you need examples/caveats).\n- For shader/material questions: use `manage_asset(action=\"search\", filter_type=\"Shader\")` to find actual shaders in the project before recommending one.\n\nPayload sizing & paging (important):\n- Many Unity queries can return very large JSON. Prefer **paged + summary-first** calls.\n- `manage_scene(action=\"get_hierarchy\")`:\n  - Use `page_size` + `cursor` and follow `next_cursor` until null.\n  - `page_size` is **items per page**; recommended starting point: **50**.\n- `manage_gameobject(action=\"get_components\")`:\n  - Start with `include_properties=false` (metadata-only) and small `page_size` (e.g. **10-25**).\n  - Only request `include_properties=true` when needed; keep `page_size` small (e.g. **3-10**) to bound payloads.\n- `manage_asset(action=\"search\")`:\n  - Use paging (`page_size`, `page_number`) and keep `page_size` modest (e.g. **25-50**) to avoid token-heavy responses.\n  - Keep `generate_preview=false` unless you explicitly need thumbnails (previews may include large base64 payloads).\n"}}
SEND {"method":"notifications/initialized","jsonrpc":"2.0"}
SEND {"method":"tools/call","params":{"arguments":{"init_timeout":120000,"test_names":["Match3.Tests.BoardInputRecoverySmokeTests","Match3.Tests.GemVisualReadabilityTests","Match3.Tests.GeneratedBattleUiSmokeTests"],"include_details":false,"include_failed_tests":true,"mode":"PlayMode"},"name":"run_tests"},"id":2,"jsonrpc":"2.0"}
OUT {"method":"notifications/tools/list_changed","jsonrpc":"2.0"}
OUT {"jsonrpc":"2.0","id":2,"result":{"_meta":{"fastmcp":{"wrap_result":true}},"content":[{"type":"text","text":"{\"success\":true,\"message\":\"Test job started.\",\"error\":null,\"data\":{\"job_id\":\"8acb3eb971d445f7a02b8a8e0f7440cb\",\"status\":\"running\",\"mode\":\"PlayMode\",\"include_details\":false,\"include_failed_tests\":true},\"hint\":null}"}],"structuredContent":{"result":{"success":true,"message":"Test job started.","error":null,"data":{"job_id":"8acb3eb971d445f7a02b8a8e0f7440cb","status":"running","mode":"PlayMode","include_details":false,"include_failed_tests":true},"hint":null}},"isError":false}}
SEND {"method":"tools/call","params":{"arguments":{"wait_timeout":30,"include_details":false,"job_id":"8acb3eb971d445f7a02b8a8e0f7440cb","include_failed_tests":true},"name":"get_test_job"},"id":100,"jsonrpc":"2.0"}
OUT {"method":"notifications/tools/list_changed","jsonrpc":"2.0"}
OUT {"jsonrpc":"2.0","id":100,"result":{"_meta":{"fastmcp":{"wrap_result":true}},"content":[{"type":"text","text":"{\"success\":true,\"message\":\"Test job status retrieved.\",\"error\":null,\"data\":{\"job_id\":\"8acb3eb971d445f7a02b8a8e0f7440cb\",\"status\":\"failed\",\"mode\":\"PlayMode\",\"started_unix_ms\":1780374140002,\"finished_unix_ms\":1780374146085,\"last_update_unix_ms\":1780374146085,\"progress\":{\"completed\":15,\"total\":15,\"current_test_full_name\":null,\"current_test_started_unix_ms\":1780374145535,\"last_finished_test_full_name\":\"Match3.Tests.GeneratedBattleUiSmokeTests.RuntimeFeedbackSingletonsClearOwnerWhenDestroyed\",\"last_finished_unix_ms\":1780374146044,\"stuck_suspected\":false,\"editor_is_focused\":false,\"blocked_reason\":null,\"failures_so_far\":[{\"full_name\":\"Match3.Tests.BoardInputRecoverySmokeTests.PortraitViewportFitRaisesBoardOnlyWhenBottomMarginIsTooTight\",\"message\":\"  Expected: -3.79500008f +/- 0.00100000005f\\r\\n  But was:  -3.61499977f\\r\\n\"}],\"failures_capped\":false},\"error\":null,\"result\":null},\"hint\":null}"}],"structuredContent":{"result":{"success":true,"message":"Test job status retrieved.","error":null,"data":{"job_id":"8acb3eb971d445f7a02b8a8e0f7440cb","status":"failed","mode":"PlayMode","started_unix_ms":1780374140002,"finished_unix_ms":1780374146085,"last_update_unix_ms":1780374146085,"progress":{"completed":15,"total":15,"current_test_full_name":null,"current_test_started_unix_ms":1780374145535,"last_finished_test_full_name":"Match3.Tests.GeneratedBattleUiSmokeTests.RuntimeFeedbackSingletonsClearOwnerWhenDestroyed","last_finished_unix_ms":1780374146044,"stuck_suspected":false,"editor_is_focused":false,"blocked_reason":null,"failures_so_far":[{"full_name":"Match3.Tests.BoardInputRecoverySmokeTests.PortraitViewportFitRaisesBoardOnlyWhenBottomMarginIsTooTight","message":"  Expected: -3.79500008f +/- 0.00100000005f\r\n  But was:  -3.61499977f\r\n"}],"failures_capped":false},"error":null,"result":null},"hint":null}},"isError":false}}
