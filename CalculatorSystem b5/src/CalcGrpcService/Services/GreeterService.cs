using CalcGrpc;
using Grpc.Core;

namespace CalcGrpcService.Services;

// 5.2.3: Hiện thực dịch vụ – kế thừa lớp cơ sở được sinh từ .proto
public class CalculatorService : Calculator.CalculatorBase
{
    public override Task<CalcReply> Add(
        CalcRequest request, ServerCallContext context)
    {
        return Task.FromResult(new CalcReply
        {
            Result = request.A + request.B
        });
    }

    public override Task<CalcReply> Subtract(
        CalcRequest request, ServerCallContext context)
    {
        return Task.FromResult(new CalcReply
        {
            Result = request.A - request.B
        });
    }

    public override Task<CalcReply> Multiply(
        CalcRequest request, ServerCallContext context)
    {
        return Task.FromResult(new CalcReply
        {
            Result = request.A * request.B
        });
    }

    // 5.2.5: Divide ném RpcException nếu b == 0
    public override Task<CalcReply> Divide(
        CalcRequest request, ServerCallContext context)
    {
        if (request.B == 0)
            throw new RpcException(
                new Status(StatusCode.InvalidArgument, "Khong the chia cho 0."));

        return Task.FromResult(new CalcReply
        {
            Result = request.A / request.B
        });
    }
}