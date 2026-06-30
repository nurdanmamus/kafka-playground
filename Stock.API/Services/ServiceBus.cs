using Confluent.Kafka;
using Confluent.Kafka.Admin;
using SharedEvents;

namespace Order.API.Services;

public class ServiceBus(IConfiguration configuration) : IServiceBus
{

    private readonly ProducerConfig _producerConfig = new()
    {
        BootstrapServers = configuration["BusSettings:Kafka:BootstrapServers"],
        Acks = Acks.All,
        AllowAutoCreateTopics =  true,
    };

    public async Task<bool> Publish<T1, T2>(T1 key, T2 value, string topicOrQueueName)
    {
        using var producer = new ProducerBuilder<T1, T2>(_producerConfig)
            .SetKeySerializer(new CustomKeySerializer<T1>())
            .SetValueSerializer(new CustomValueSerializer<T2>())
            .Build();

        var message = new Message<T1, T2>()
        {
            Key = key,
            Value = value,
        };
        
        var result = await producer.ProduceAsync(topicOrQueueName, message);
        
        return result.Status == PersistenceStatus.Persisted;
    }

    public async Task CreateTopicOrQueue(List<string> topicOrQueueNameList)
    {
        using var adminClient = new AdminClientBuilder(new AdminClientConfig()
        {
            BootstrapServers =  configuration["BusSettings:Kafka:BootstrapServers"]
        }).Build();
        try
        {
            foreach (var topicOrQueueName in topicOrQueueNameList)
            {
                await adminClient.CreateTopicsAsync(new[]
                {
                    new TopicSpecification()
                    {
                        Name = topicOrQueueName,
                        NumPartitions = 6,
                        ReplicationFactor = 1
                    }
                });
                Console.WriteLine("Created topic: " + topicOrQueueName);
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
    }
}