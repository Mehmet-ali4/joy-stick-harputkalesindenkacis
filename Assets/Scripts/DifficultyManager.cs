using UnityEngine;

public sealed class DifficultyManager
{
    public enum Mode { Easy, Normal, Hard }
    public Mode Selected { get; private set; } = Mode.Normal;
    public string Label => Pick("Kolay", "Orta", "Zor");
    public float Health => Pick(125f, 100f, 90f);
    public float Damage => Pick(.65f, 1f, 1.4f);
    public float SpeedAndSight => Pick(.8f, 1f, 1.2f);
    public float BossHealth => Pick(1f, 1f, 1.3f);
    public float Duration => Pick(360f, 300f, 240f);

    T Pick<T>(T easy, T normal, T hard) => Selected == Mode.Easy ? easy : Selected == Mode.Hard ? hard : normal;
    public void Select(Mode mode) => Selected = mode;
}
