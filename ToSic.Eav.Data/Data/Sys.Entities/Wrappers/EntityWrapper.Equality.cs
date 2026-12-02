namespace ToSic.Eav.Data.Sys.Entities;

partial class EntityWrapper: IEquatable<IEntityWrapper>, IEquatable<IMultiWrapper<IEntity>>
{
    private IEntity? _rootContentsForEqualityCheck;

    public IEntity? GetRootContentsForEqualityCheck() => _rootContentsForEqualityCheck;

    public static bool operator ==(EntityWrapper d1, IEntityWrapper d2) => MultiWrapperEquality.IsEqual(d1, d2);

    public static bool operator !=(EntityWrapper d1, IEntityWrapper d2) => !MultiWrapperEquality.IsEqual(d1, d2);

    public static bool operator ==(EntityWrapper d1, IMultiWrapper<IEntity> d2) => MultiWrapperEquality.IsEqual(d1, d2);

    public static bool operator !=(EntityWrapper d1, IMultiWrapper<IEntity> d2) => !MultiWrapperEquality.IsEqual(d1, d2);


    public bool Equals(IEntityWrapper? other) => MultiWrapperEquality.IsEqual(this, other);

    public bool Equals(IMultiWrapper<IEntity>? other) => MultiWrapperEquality.IsEqual(this, other);

    public override bool Equals(object? other) => MultiWrapperEquality.EqualsObj(this, other);

    public override int GetHashCode() => MultiWrapperEquality.GetWrappedHashCode(this);
}