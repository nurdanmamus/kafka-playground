using Kafka.Producer;

Console.WriteLine("Kafka Producer");

var kafkaService = new KafkaService();
var topicName = "retention-topic";
await kafkaService.CreateTopicWithRetentionAsync(topicName);
await kafkaService.SendMessageWithAcknowledge(topicName);

