namespace Virtuoso.Core.Abstractions;

using Virtuoso.Core.Models;

public interface IHotkeySource
{
    event Action<HotkeyCommand>? Pressed;
    void Start();
    void Stop();
}
