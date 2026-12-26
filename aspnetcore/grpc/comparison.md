---
title: Compare gRPC services with HTTP APIs
description: Learn how gRPC compares with HTTP APIs and what it's recommend scenarios are.
monikerRange: '>= aspnetcore-10.0'
ms.date: 12/02/2026
---
# Compare gRPC services with HTTP APIs

[!INCLUDE[](~/includes/not-latest-version-without-not-supported-content.md)]

By [James Newton-King](https://twitter.com/jamesnk)

This article explains how [gRPC services](https://grpc.io/docs/guides/) compare to HTTP APIs with JSON (including ASP.NET Core [web APIs](../web-api/index.md)). The technology used to provide an API for your app is an important choice, and gRPC offers unique benefits compared to HTTP APIs. This article discusses the strengths and weaknesses of gRPC and recommends scenarios for using gRPC over other technologies.

## High-level comparison

The following table offers a high-level comparison of features between gRPC and HTTP APIs with JSON.

| Feature          | gRPC                                               | HTTP APIs with JSON           |
| ---------------- | -------------------------------------------------- | ----------------------------- |
| Contract         | Required (`.proto`)                                | Optional (OpenAPI)            |
| Protocol         | HTTP/2                                             | HTTP                          |
| Payload          | [Protobuf (small, binary)](#performance)           | JSON (large, human readable)  |
| Prescriptiveness | [Strict specification](#strict-specification)      | Loose. Any HTTP is valid.     |
| Streaming        | [Client, server, bi-directional](#streaming)       | Client, server                |
| Browser support  | [No (requires grpc-web)](#limited-browser-support) | Yes                           |
| Security         | Transport (TLS)                                    | Transport (TLS)               |
| Client code-generation | [Yes](#code-generation)                      | OpenAPI + third-party tooling |

## gRPC strengths

### Performance

gRPC messages are serialized using [Protobuf](https://developers.google.com/protocol-buffers/docs/overview), an efficient binary message format. Protobuf serializes very quickly on the server and client. Protobuf serialization results in small message payloads, important in limited bandwidth scenarios like mobile apps.

gRPC is designed for HTTP/2, a major revision of HTTP that provides significant performance benefits over HTTP 1.x:

* Binary framing and compression. HTTP/2 protocol is compact and efficient both in sending and receiving.
* Multiplexing of multiple HTTP/2 calls over a single TCP connection. Multiplexing eliminates [head-of-line blocking](https://en.wikipedia.org/wiki/Head-of-line_blocking).

HTTP/2 is not exclusive to gRPC. Many request types, including HTTP APIs with JSON, can use HTTP/2 and benefit from its performance improvements.

### Code generation

All gRPC frameworks provide first-class support for code generation. A core file to gRPC development is the [`.proto` file](https://developers.google.com/protocol-buffers/docs/proto3), which defines the contract of gRPC services and messages. From this file, gRPC frameworks generate a service base class, messages, and a complete client.

By sharing the `.proto` file between the server and client, messages and client code can be generated from end to end. Code generation of the client eliminates duplication of messages on the client and server, and creates a strongly-typed client for you. Not having to write a client saves significant development time in applications with many services.

### Strict specification

A formal specification for HTTP API with JSON doesn't exist. Developers debate the best format of URLs, HTTP verbs, and response codes.

The [gRPC specification](https://github.com/grpc/grpc/blob/master/doc/PROTOCOL-HTTP2.md) is prescriptive about the format a gRPC service must follow. gRPC eliminates debate and saves developer time because gRPC is consistent across platforms and implementations.

### Streaming

HTTP/2 provides a foundation for long-lived, real-time communication streams. gRPC provides first-class support for streaming through HTTP/2.

A gRPC service supports all streaming combinations:

* Unary (no streaming)
* Server to client streaming
* Client to server streaming
* Bi-directional streaming

### Deadline/timeouts and cancellation

gRPC allows clients to specify how long they are willing to wait for an RPC to complete. The [deadline](https://grpc.io/blog/deadlines) is sent to the server, and the server can decide what action to take if it exceeds the deadline. For example, the server might cancel in-progress gRPC/HTTP/database requests on timeout.

Propagating the deadline and cancellation through child gRPC calls helps enforce resource usage limits.

## gRPC recommended scenarios

gRPC is well suited to the following scenarios:

* **Microservices**: gRPC is designed for low latency and high throughput communication. gRPC is great for lightweight microservices where efficiency is critical.
* **Point-to-point real-time communication**: gRPC has excellent support for bi-directional streaming. gRPC services can push messages in real-time without polling.
* **Polyglot environments**: gRPC tooling supports all popular development languages, making gRPC a good choice for multi-language environments.
* **Network constrained environments**: gRPC messages are serialized with Protobuf, a lightweight message format. A gRPC message is always smaller than an equivalent JSON message.
* **Inter-process communication (IPC)**: IPC transports such as Unix domain sockets and named pipes can be used with gRPC to communicate between apps on the same machine. For more information, see [Inter-process communication with gRPC](interprocess.md).

## gRPC weaknesses

### Limited browser support

It's impossible to directly call a gRPC service from a browser today. gRPC heavily uses HTTP/2 features and no browser provides the level of control required over web requests to support a gRPC client. For example, browsers do not allow a caller to require that HTTP/2 be used, or provide access to underlying HTTP/2 frames.

gRPC on ASP.NET Core offers two browser-compatible solutions:

* **gRPC-Web** allows browser apps to call gRPC services with the gRPC-Web client and Protobuf. gRPC-Web requires the browser app to generate a gRPC client. gRPC-Web allows browser apps to benefit from the high-performance and low network usage of gRPC.

  .NET has built-in support for gRPC-Web. For more information, see [gRPC-Web in ASP.NET Core gRPC apps](grpcweb.md).

* **gRPC JSON transcoding** allows browser apps to call gRPC services as if they were RESTful APIs with JSON. The browser app doesn't need to generate a gRPC client or know anything about gRPC. RESTful APIs can be automatically created from gRPC services by annotating the `.proto` file with HTTP metadata. Transcoding allows an app to support both gRPC and JSON web APIs without duplicating the effort of building separate services for both.

  .NET has built-in support for creating JSON web APIs from gRPC services. For more information, see [gRPC JSON transcoding in ASP.NET Core gRPC apps](json-transcoding.md).

> [!NOTE]
> gRPC JSON transcoding requires .NET 7 or later.

### Not human readable

HTTP API requests are sent as text and can be read and created by humans.

gRPC messages are encoded with Protobuf by default. While Protobuf is efficient to send and receive, its binary format isn't human readable. Protobuf requires the message's interface description specified in the `.proto` file to properly deserialize. Additional tooling is required to analyze Protobuf payloads on the wire and to compose requests by hand.

Features such as [server reflection](https://github.com/grpc/grpc/blob/master/doc/server-reflection.md) and the [gRPC command line tool](https://github.com/grpc/grpc/blob/master/doc/command_line_tool.md) exist to assist with binary Protobuf messages. Also, Protobuf messages support [conversion to and from JSON](https://developers.google.com/protocol-buffers/docs/proto3#json). The built-in JSON conversion provides an efficient way to convert Protobuf messages to and from human readable form when debugging.

## Alternative framework scenarios

Other frameworks are recommended over gRPC in the following scenarios:

* **Browser accessible APIs**: gRPC isn't fully supported in the browser. gRPC-Web can offer browser support, but it has limitations and introduces a server proxy.
* **Broadcast real-time communication**: gRPC supports real-time communication via streaming, but the concept of broadcasting a message out to registered connections doesn't exist. For example in a chat room scenario where new chat messages should be sent to all clients in the chat room, each gRPC call is required to individually stream new chat messages to the client. [SignalR](../signalr/introduction.md) is a useful framework for this scenario. SignalR has the concept of persistent connections and built-in support for broadcasting messages.

## Compare gRPC with SignalR

Both gRPC and [SignalR](../signalr/introduction.md) support real-time streaming communication, but they are designed for different scenarios and architectural patterns.

### Feature comparison

| Feature | gRPC | SignalR |
| ------- | ---- | ------- |
| **Primary focus** | High-performance service-to-service RPC and microservices | Real-time push notifications and duplex client-server communication |
| **Communication pattern** | Point-to-point RPC, client/server/bidirectional streaming | Hub-based publish/subscribe, direct client messaging, and broadcasting |
| **Browser support** | Limited; requires [gRPC-Web](grpcweb.md) (with middleware or proxy) or [JSON transcoding](json-transcoding.md) | First-class native browser support with automatic transport fallback |
| **Transports** | HTTP/2 (over TCP, [Unix domain sockets, or named pipes](interprocess.md)) | WebSockets, server-sent events, long polling |
| **Payload format** | [Protobuf (binary)](#performance) | JSON or [MessagePack](../signalr/messagepackhubprotocol.md) |
| **Contract** | Required (`.proto`) | Optional (strongly typed hubs supported in .NET) |
| **Client targeting** | Caller-specific (each RPC serves only the calling client; no built-in broadcasting or group management) | Individual connections, [users](../signalr/authn-and-authz.md#use-claims-to-customize-identity-handling), or arbitrary [groups](../signalr/groups.md) |

### When to choose gRPC

Choose gRPC for:

* **Microservices and backend communications**: Low-latency, high-throughput RPC between backend services where binary payloads and strict contracts improve efficiency.
* **Polyglot ecosystems**: Strong cross-platform tooling across languages (C#, Go, Java, Python, C++, etc.) driven by `.proto` contracts.
* **Streaming pipelines**: Point-to-point data pipelines requiring fine-grained stream flow control and deadlines/cancellation propagation.

### When to choose SignalR

Choose SignalR for:

* **Real-time browser and client push notifications**: Live dashboards, collaborative editing, gaming, and chat applications connecting browsers or mobile apps to the server.
* **Broadcasting and multicast messaging**: Sending updates to multiple connected clients simultaneously using `Clients.All` or `Clients.Group(...)`.
* **Dynamic connection management**: Applications needing built-in connection lifecycle management, automatic reconnects, and fallback transports when WebSockets are unavailable or blocked by network proxies.

## Related content

* [Create a .NET gRPC client and server in ASP.NET Core](../tutorials/grpc/grpc-start.md)
* [Overview for gRPC on .NET](index.md)
* [gRPC Services with C#](basics.md)
* [Migrate gRPC from C-core to gRPC for .NET](migration.md)
* [Overview of ASP.NET Core SignalR](../signalr/introduction.md)
