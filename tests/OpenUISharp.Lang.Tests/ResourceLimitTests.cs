using OpenUISharp.Avalonia.Media.Controls;
using OpenUISharp.Avalonia.Shader.Controls;
using Xunit;

namespace OpenUISharp.Lang.Tests;

public sealed class ResourceLimitTests
{
    [Fact]
    public async Task PosterReadStopsAtFirstExcessByteWithoutContentLength()
    {
        using var input = new MemoryStream(new byte[MediaImageLoader.MaxBytes + 1024]);
        Assert.Null(await MediaImageLoader.ReadBoundedAsync(input, default));
        Assert.Equal(MediaImageLoader.MaxBytes + 1, input.Position);
    }

    [Fact]
    public async Task PosterReadAcceptsExactLimitAndRejectsEmptyInput()
    {
        using var input = new MemoryStream(new byte[MediaImageLoader.MaxBytes]);
        Assert.Equal(MediaImageLoader.MaxBytes, (await MediaImageLoader.ReadBoundedAsync(input, default))?.Length);
        Assert.Null(await MediaImageLoader.ReadBoundedAsync(input, default));
    }

    [Theory]
    [InlineData(2048, 2048, true)]
    [InlineData(4096, 1024, true)]
    [InlineData(4097, 1, false)]
    [InlineData(2048, 2049, false)]
    [InlineData(0, 1, false)]
    public void PosterDimensionsAreBounded(int width, int height, bool allowed) =>
        Assert.Equal(allowed, MediaImageLoader.FitsDimensions(width, height));

    [Fact]
    public void RestrictedShaderBudgetReusesReleasedSlots()
    {
        var budget = new ShaderBudget();
        Assert.True(budget.TryAcquire());
        Assert.True(budget.TryAcquire());
        Assert.False(budget.TryAcquire());
        budget.Release();
        Assert.True(budget.TryAcquire());
        Assert.False(budget.TryAcquire());
    }

    [Fact]
    public void RestrictedShaderRejectsExpensiveFeatures()
    {
        const string simple = "half4 main(float2 p) { return half4(1); }";
        Assert.Null(ShaderBudget.Validate(simple));
        Assert.NotNull(ShaderBudget.Validate("uniform shader iPreviousFrame; " + simple));
        Assert.NotNull(ShaderBudget.Validate("float f(){ return 1; } " + simple));
        Assert.NotNull(ShaderBudget.Validate("half4 main(float2 p){ for(int i=0;i<10;i++) p++; return half4(1); }"));
        Assert.NotNull(ShaderBudget.Validate(simple.PadRight(4097)));
        Assert.NotNull(ShaderBudget.Validate(simple + new string(';', 48)));
    }
}
