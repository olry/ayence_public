namespace Ayence.Contracts;

public readonly record struct UserId(Guid Value) { public override string ToString() => Value.ToString(); }
public readonly record struct CourseId(Guid Value) { public override string ToString() => Value.ToString(); }
public readonly record struct TopicId(Guid Value) { public override string ToString() => Value.ToString(); }
public readonly record struct ItemId(Guid Value) { public override string ToString() => Value.ToString(); }
public readonly record struct MaterialId(Guid Value) { public override string ToString() => Value.ToString(); }
