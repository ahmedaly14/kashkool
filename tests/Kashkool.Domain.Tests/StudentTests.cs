using Kashkool.Domain.Common;
using Kashkool.Domain.Entities;
using Xunit;

namespace Kashkool.Domain.Tests;

public class StudentTests
{
    [Fact]
    public void Create_TrimsName_AndKeepsFee()
    {
        var student = Student.Create(Guid.NewGuid(), "  يوسف محمد  ", null, 400m);
        Assert.Equal("يوسف محمد", student.Name);
        Assert.Equal(400m, student.MonthlyFee);
        Assert.True(student.IsActive);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_RejectsEmptyName(string name)
    {
        Assert.Throws<DomainException>(() => Student.Create(Guid.NewGuid(), name, null, 100m));
    }

    [Fact]
    public void Create_RejectsNegativeFee()
    {
        Assert.Throws<DomainException>(() => Student.Create(Guid.NewGuid(), "مريم", null, -1m));
    }

    [Fact]
    public void Create_RejectsMissingWorkspace()
    {
        Assert.Throws<DomainException>(() => Student.Create(Guid.Empty, "مريم", null, 100m));
    }

    [Theory]
    [InlineData("01001234567", "01001234567")]
    [InlineData("+20 100 123 4567", "01001234567")]
    [InlineData("00201001234567", "01001234567")]
    [InlineData("201001234567", "01001234567")]
    [InlineData(null, null)]
    public void NormalizePhone_HandlesEgyptianFormats(string? input, string? expected)
    {
        Assert.Equal(expected, Student.NormalizePhone(input));
    }

    [Fact]
    public void NormalizePhone_RejectsGarbage()
    {
        Assert.Throws<DomainException>(() => Student.NormalizePhone("123"));
    }

    [Fact]
    public void Deactivate_HidesStudentWithoutDeleting()
    {
        var student = Student.Create(Guid.NewGuid(), "عمر", "01001234567", 350m);
        student.Deactivate();
        Assert.False(student.IsActive);
        Assert.Equal("عمر", student.Name);
    }
}
