export function connect(dotNetBridge) {
    window.syntaxApi = {
        async call(method, payload = {}) {
            const result = await dotNetBridge.invokeMethodAsync(
                "CallAsync",
                method,
                JSON.stringify(payload),
            );

            return JSON.parse(result);
        },
    };
}

export function disconnect() {
    delete window.syntaxApi;
}
