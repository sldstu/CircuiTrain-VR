# Tripo API Integration Plan

Version 0.1  
Status Feasibility note  
Last updated 2026-09-13

## Feasibility

Yes, Tripo can be automated through its official v3 API. The API supports text-to-model, image-to-model, multiview-to-model, file upload, task polling, mesh decimation, format conversion and rigging. Requests use the base URL `https://openapi.tripo3d.ai/v3` and a bearer API key. Generation is asynchronous: create a task, poll its `task_id`, then download the successful output. See the [official Tripo API introduction](https://developers.tripo3d.ai/en/docs/introduction).

However, this is a separate product and billing system from Tripo Studio. Studio Pro credits are not automatically available to API jobs. The official support documentation states that the web application and API have independent billing and require separate top-ups. See [Tripo API support FAQ](https://docs.tripo3d.ai/other/support-faq.html).

## What this means for CircuiTrain

For the no-extra-spending plan, keep generation inside Tripo Studio using the Pro subscription and its Studio/DCC bridge if the Unity integration is available in the account. Do not enable the API route unless the owner explicitly accepts a separate API balance and cost.

We can build an editor-only Tripo Bridge that:

1. Reads a selected concept image and prompt record.
2. Uploads the image if required.
3. Creates an image-to-model or text-to-model task.
4. Polls until queued, running, success, failed or cancelled.
5. Downloads the GLB/FBX and records the task ID, source hash and prompt.
6. Places the raw result in `Assets/_CircuiTrain/Art/Environment/<Location>/` for review.
7. Runs the existing Blender/Unity optimization and prefab validation pipeline.
8. Requires owner approval before publishing the derivative into production folders.

## Important limits

- A Tripo Pro Studio subscription does not automatically prove that API credits or API access are enabled; confirm this in the Tripo Console.
- The API key must never be committed to Git, placed in a Unity build, or stored in a shared scene/asset. Use a local editor secret or environment-level credential.
- Generation consumes credits and may fail or produce unusable topology. Never overwrite the original source.
- This workflow generates modular pieces. It does not replace Unity/Blender assembly of a playable room.
- The project exposes a Unity MCP generation bridge that can route Tripo jobs, but no Unity Editor instance was connected during this check. Provider configuration and the secure API key still need to be confirmed from a running Unity Editor.

## Recommended integration boundary

Keep the bridge outside runtime gameplay. Use the Studio/DCC bridge or manual Studio export for the no-extra-cost path. If an API bridge is later approved, use it as a local editor/command-line content tool. Unity should consume reviewed prefabs, not call Tripo during play or in an Android build.

## First pilot

Start with one low-risk, reusable prop such as `HUB-LIGHT-01` or `HUB-SHELF-01`. Verify authentication, credit use, task polling, download, Blender optimization, Unity import and provenance recording before batching environment pieces.

## Required owner action

Create or confirm an API key in the Tripo Console, then provide it through a secure local configuration method rather than chat. Do not send the key in a message or commit it to the repository.
