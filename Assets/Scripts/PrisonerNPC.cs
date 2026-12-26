using UnityEngine;

public sealed class PrisonerNPC : MonoBehaviour
{
    public const string Friend = "Sonunda hücrenden kurtuldun dostum! Vaktimiz dar; güneş doğarken (Saat 06:00) Kral adamlarıyla kaleye varacak. Şafak sökmeden bu surlardan çıkamazsan hepimiz biteriz! Karşı hücredeki ihtiyar zindanın sırrını bilir, ona kulak ver.";
    public const string Elder = "Harput taşı süt ile,\nYoğrulmuştur dert ile.\nMeşale yak çatlağa,\nAnahtar gelir ele.";
    public bool Heard { get; private set; }
    public void Speak() => Heard = true;
}
