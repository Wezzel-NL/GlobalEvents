# Global Events

[![Unity 2022.2+](https://img.shields.io/badge/Unity-2022.2%2B-black?logo=unity)](https://unity.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE.md)

A low-allocation global event system for Unity.

Global Events lets you connect classes through a lightweight, event-based architecture. Instead of wiring up direct references between systems, components raise and listen to global events, which keeps your code decoupled, easier to test and easier to extend.

## Features

- **Decoupled architecture** – systems communicate through events instead of direct references.
- **Allocation-free synchronous events** – raising and handling synchronous events produces no garbage, keeping the GC quiet during gameplay.
- **Async support** – async events use [UniTask](https://github.com/Cysharp/UniTask) when it is installed and fall back to the standard `System.Threading.Tasks.Task` when it is not. Async code does allocate, so use synchronous events on hot paths where every allocation counts.
- **Simple API** – minimal setup to start sending and receiving events.

## Requirements

- Unity **2022.2** or newer
- Optional: [UniTask](https://github.com/Cysharp/UniTask) **2.0.0** or newer

## Installation

Open **Window → Package Manager**, click the **+** button, choose **Add package from git URL...** and enter:

```
https://github.com/Wezzel-NL/GlobalEvents.git
```

### Alternative: edit `manifest.json`

Add the package to the `dependencies` block of `Packages/manifest.json` in your project:

```json
{
  "dependencies": {
    "com.wezzelnl.globalevents": "https://github.com/Wezzel-NL/GlobalEvents.git"
  }
}
```

To lock to a specific version, append a tag or commit hash, for example `https://github.com/Wezzel-NL/GlobalEvents.git#1.0.0`.

### Optional: UniTask

If UniTask is installed through the Package Manager, Global Events detects it and switches all async events from `Task` to `UniTask`. No further setup is needed.

This changes the return type of async listeners and `GlobalEvent.InvokeAsync`. If you add UniTask to a project that already has async listeners, change them from `async Task` to `async UniTask`. The samples below use `Task`; with UniTask installed, use `UniTask` instead.

If you installed UniTask as a `.unitypackage`, it cannot be detected automatically. Add `GLOBALEVENTS_UNITASK` to **Project Settings → Player → Scripting Define Symbols** to enable it.

## Usage

<!-- TODO: Add code samples -->

### Defining an event

```csharp
//Normal (synchronous)

public struct MyEvent : IGlobalEvent
{
    public int Parameter { get; }

    public MyEvent(int parameter)
    {
        Paramter = parameter;
    }
}


//Async (Task)

public struct MyAsyncEvent : IAsyncGlobalEvent
{
    public int Parameter { get; }

    public MyAsyncEvent(int parameter)
    {
        Paramter = parameter;
    }
}
```

### Listening to an event

```csharp
//Normal (synchronous)
public class Example : MonoBehaviour
{
    void OnEnable()
    {
        GlobalEvent.AddListener<MyEvent>(MyEventListener);
    }

    void OnDisable()
    {
        GlobalEvent.RemoveListener<MyEvent>(MyEventListener);
    }
    
    void MyEventListener(in MyEvent evt)
    {
        Debug.Log($"Event raised! Parameter: {evt.Parameter}");
    }
}

//Async (Task)
public class Example : MonoBehaviour
{
    private void OnEnable()
    {
        GlobalEvent.AddAsyncListener<MyAsyncEvent>(MyEventListener);
    }

    private void OnDisable()
    {
        GlobalEvent.RemoveAsyncListener<MyAsyncEvent>(MyEventListener);
    }
    
    private async Task MyEventListener(MyAsyncEvent evt, CancellationToken ct)
    {
        Debug.Log($"Event raised! Waiting for {evt.Parameter} seconds!");
        await Task.Delay(TimeSpan.FromSeconds(evt.Parameter), ct);
        Debug.Log("Event completed!");
    }
}
```

### Raising an event

```csharp
//Normal (synchronous)
public class Example : MonoBehaviour
{
    public void InvokeFromSyncMethod()
    {
        var parameter = 1;
        var evt = new MyEvent(parameter);
        GlobalEvent.Invoke(evt);
    }
}

//Async (Task)
public class Example : MonoBehaviour
{
    public async void InvokeFromSyncMethod()
    {
        var parameter = 1;
        var evt = new MyAsyncEvent(parameter);

        try
        {
            await GlobalEvent.InvokeAsync(evt, destroyCancellationToken);
        }
        catch (OperationCanceledException) { }
    }
    
    public async Task InvokeFromAsyncMethod(CancellationToken ct)
    {
        var parameter = 1;
        var evt = new MyAsyncEvent(parameter);
        await GlobalEvent.InvokeAsync(evt, ct);
    }
}
```

## Contributing

Issues and pull requests are welcome. If you find a bug or have a feature request, please [open an issue](https://github.com/Wezzel-NL/GlobalEvents/issues).

## License

This project is licensed under the [MIT License](LICENSE.md).

© WezzelNL