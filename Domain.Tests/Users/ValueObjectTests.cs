using Domain.Common;
using Domain.Users.ValueObjects;
using FluentAssertions;
using Xunit;

namespace Domain.Tests.Users;

/// <summary>
/// Guards the shared ValueObject equality contract: structural equality by
/// type + components, and an order-sensitive hash code.
/// </summary>
public class ValueObjectTests
{
    private sealed class Pair : ValueObject
    {
        private readonly string _first;
        private readonly string _second;

        public Pair(string first, string second)
        {
            _first = first;
            _second = second;
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return _first;
            yield return _second;
        }
    }

    [Fact]
    public void Equals_WithSameComponents_ShouldBeTrue()
    {
        new Pair("a", "b").Equals(new Pair("a", "b")).Should().BeTrue();
        new Pair("a", "b").GetHashCode().Should().Be(new Pair("a", "b").GetHashCode());
    }

    [Fact]
    public void Equals_IsOrderSensitive()
    {
        new Pair("a", "b").Equals(new Pair("b", "a")).Should().BeFalse();
        new Pair("a", "b").GetHashCode().Should().NotBe(new Pair("b", "a").GetHashCode());
    }

    [Fact]
    public void Equals_WithDifferentTypes_ShouldBeFalse()
    {
        var email = Email.Create("user@example.com").Value;

        email.Equals(new Pair("user@example.com", "x")).Should().BeFalse();
        email.Equals("user@example.com").Should().BeFalse();
        email.Equals(null).Should().BeFalse();
    }

    [Fact]
    public void Email_Equality_IsCaseInsensitive_BecauseValueIsNormalized()
    {
        var upper = Email.Create("USER@Example.COM").Value;
        var lower = Email.Create("user@example.com").Value;

        upper.Should().Be(lower);
        upper.GetHashCode().Should().Be(lower.GetHashCode());
    }
}
