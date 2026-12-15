using Xunit;
namespace PhoneBox.Agent.Tests;
public class OrbitLinkTests
{
    [Theory]
    [InlineData(false,true,false,true,"left",true,false,false,"unavailable")]
    [InlineData(true,false,false,true,"left",true,false,false,"expired")]
    [InlineData(true,true,false,false,"left",true,false,false,"expired")]
    [InlineData(true,true,true,true,"left",true,false,false,"busy")]
    [InlineData(true,true,false,true,"wrong",true,false,false,"side")]
    [InlineData(true,true,false,true,"right",false,false,false,"accessibility")]
    [InlineData(true,true,false,true,"right",true,true,false,"locked")]
    [InlineData(true,true,false,true,"right",true,null,false,"locked")]
    [InlineData(true,true,false,true,"right",true,false,true,"secure")]
    [InlineData(true,true,false,true,"right",true,false,false,null)]
    public void ApprovalRejectsUnsafeOrStaleRequests(bool mac,bool valid,bool busy,bool same,string side,bool accessible,bool? locked,bool secure,string? expected)
        => Assert.Equal(expected,OrbitLink.ApprovalProblem(mac,valid,busy,same,side,accessible,locked,secure));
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
