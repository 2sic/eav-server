namespace ToSic.Eav.Models;

partial class ModelFromEntityClassic
    : IMultiWrapper<IEntity>,
        IEquatable<ModelFromEntityClassic>
{
    // 2026-08-05 2dm - dropped this, I think it doesn't make sense to make a model equal to the underlying entity
    //bool IEquatable<IEntity>.Equals(IEntity? other) => Equals(other);

    public bool Equals(ModelFromEntityClassic? other)
        => MultiWrapperEquality.EqualsWrapper(this, other);

    /// <summary>
    /// Ensure that the equality check is done correctly.
    /// If two objects wrap the same item, they will be considered equal.
    /// </summary>
    public override bool Equals(object? b)
        => MultiWrapperEquality.EqualsObj(this, b);

    [PrivateApi]
    [ShowApiWhenReleased(ShowApiMode.Never)]
    public override int GetHashCode()
        => MultiWrapperEquality.GetWrappedHashCode(this);

    IEntity? IMultiWrapper<IEntity>.GetRootContentsForEqualityCheck() =>
        (Entity as IMultiWrapper<IEntity>)?.GetRootContentsForEqualityCheck() ?? Entity;

    /// <summary>
    /// Ensure that the equality check is done correctly.
    /// If two objects wrap the same item, they will be considered equal.
    /// </summary>
    /// <param name="a">first item to compare</param>
    /// <param name="b">second item to compare</param>
    /// <returns>true, if both wrappers are the same type and wrap the same entity</returns>
    public static bool operator ==(ModelFromEntityClassic a, ModelFromEntityClassic b)
        => MultiWrapperEquality.IsEqual(a, b);

    /// <summary>
    /// Ensure that the equality check is done correctly.
    /// If two objects wrap the same item, they will be considered equal.
    /// </summary>
    /// <param name="item1">first item to compare</param>
    /// <param name="item2">second item to compare</param>
    /// <returns>false, if both wrappers are the same type and wrap the same entity</returns>
    public static bool operator !=(ModelFromEntityClassic item1, ModelFromEntityClassic item2)
        => !MultiWrapperEquality.IsEqual(item1, item2);
}