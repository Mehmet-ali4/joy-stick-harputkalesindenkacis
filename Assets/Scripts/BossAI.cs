public sealed class BossAI : GuardAI
{
    public override bool Boss => true;
    protected override int MaxHealth => 150;
    protected override float Telegraph => .8f;
    protected override float Damage => 40;
}
