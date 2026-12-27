using IntegrationTests.Support;
using Xunit;

// One PostgreSQL container serves every test class in this test assembly.
[assembly: AssemblyFixture(typeof(PostgresFixture))]
