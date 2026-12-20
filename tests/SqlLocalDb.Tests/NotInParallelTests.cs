// Copyright (c) Martin Costello, 2012-2018. All rights reserved.
// Licensed under the Apache 2.0 license. See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging;

namespace MartinCostello.SqlLocalDb;

/// <summary>
/// A class containing tests that perform global operations that may cause other tests to fail if run in parallel.
/// </summary>
/// <param name="outputHelper">The <see cref="ITestOutputHelper"/> to use.</param>
[CollectionDefinition("NotInParallel", DisableParallelization = true)]
[Collection("NotInParallel")]
public class NotInParallelTests(ITestOutputHelper outputHelper)
{
    private readonly ILoggerFactory _loggerFactory = outputHelper.ToLoggerFactory();

    [WindowsOnlyFact]
    public void Can_Get_Instance_Names_If_More_Instances_Exist_Than_Initially_Allocated_For()
    {
        // Arrange - Create more instances than names are optimistically allocated for
        using var api = new SqlLocalDbApi(_loggerFactory);

        string[] expected = [.. Enumerable.Range(0, 17).Select((_) => Guid.NewGuid().ToString())];

        try
        {
            foreach (string instanceName in expected)
            {
                api.CreateInstance(instanceName);
            }

            // Act
            IReadOnlyList<string> actual = api.GetInstanceNames();

            // Assert
            actual.Count.ShouldBeGreaterThanOrEqualTo(expected.Length);

            foreach (string instanceName in expected)
            {
                actual.ShouldContain(instanceName, StringComparer.OrdinalIgnoreCase);
            }
        }
        finally
        {
            foreach (string instanceName in expected)
            {
                api.DeleteInstanceInternal(instanceName, throwIfNotFound: false, deleteFiles: true);
            }
        }
    }

    [WindowsCIOnlyFact(Skip = "Causes test flakiness")]
    public void Can_Delete_User_Instances()
    {
        // Arrange
        using var actual = new SqlLocalDbApi(_loggerFactory);
        actual.CreateInstance(Guid.NewGuid().ToString());

        IReadOnlyList<string> namesBefore = actual.GetInstanceNames();

        // Act
        int deleted = actual.DeleteUserInstances(deleteFiles: true);

        // Assert
        deleted.ShouldBeGreaterThanOrEqualTo(1);

        IReadOnlyList<string> namesAfter = actual.GetInstanceNames();

        int instancesDeleted = namesBefore.Count((p) => !namesAfter.Contains(p));

        instancesDeleted.ShouldBeGreaterThanOrEqualTo(1);
    }
}
