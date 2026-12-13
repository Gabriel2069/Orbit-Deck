using Xunit;
namespace PhoneBox.Agent.Tests;
public class OrbitLinkTests
{
    [Theory]
    [InlineData(true,0,-2,0,1000,true)]
    [InlineData(true,0,2,0,1000,false)]
    [InlineData(false,999,2,0,1000,true)]
    [InlineData(false,500,2,0,1000,false)]
    [InlineData(true,-1920,-3,-1920,1440,true)]
    public void OnlyOutsideEdgeAndOutwardMotion(bool left,double x,double dx,double min,double max,bool expected)
        => Assert.Equal(expected,OrbitLink.AtEdge(left,x,dx,min,max));
    [Theory]
    [InlineData(true,638,3,640,true)]
    [InlineData(true,638,-3,640,false)]
    [InlineData(false,1,-3,640,true)]
    [InlineData(false,1,3,640,false)]
    public void ReturnAcrossTheFacingEdge(bool left,double x,double dx,int width,bool expected)
        => Assert.Equal(expected,OrbitLink.CrossingBack(left,x,dx,width));
}
