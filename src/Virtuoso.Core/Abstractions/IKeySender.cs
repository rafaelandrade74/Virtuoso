namespace Virtuoso.Core.Abstractions;

public interface IKeySender
{
    void Down(string key, int midiNote = -1);
    void Up(string key, int midiNote = -1);
    void ReleaseAll();
}
