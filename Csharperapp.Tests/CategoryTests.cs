using Xunit;
using Csharperapp.Domain;

public class CategoryTests
{
    [Fact]
    public void CanStart_ValidCategory_ReturnsTrue()
    {
        // Arrange
        var category = new Category
        {
            Count = 5,
            Seconds = 30
        };

        // Act
        bool result = category.CanStart();

        // Assert
        Assert.True(result);
    }
}
