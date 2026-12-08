using Microsoft.AspNetCore.SignalR;

namespace WhatTheFact.Api.Game;

/// <summary>Turns any <see cref="GameException"/> into a <see cref="HubException"/> so the client gets the i18n code.</summary>
public sealed class GameExceptionHubFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext context,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        try
        {
            return await next(context);
        }
        catch (GameException ex)
        {
            throw new HubException(ex.Code);
        }
    }
}
