using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Services;

    // ServiceResult tests for v0.6 (4). ServiceResult carries either a value or an error code + message.
    [TestClass]
    public class ServiceResultTests
    {
        // SV01: success -> IsSuccess true, holds the value, no error code
        [TestMethod]
        public void SV01_Success_HoldsValue()
        {
            ServiceResult<int> result = ServiceResult<int>.Success(5);

            Assert.IsTrue(result.GetIsSuccess());
            Assert.AreEqual(5, result.GetValue());
            Assert.IsNull(result.GetErrorCode());
        }

        // SV02: failure -> IsSuccess false, holds the error code and message
        [TestMethod]
        public void SV02_Failure_HoldsCodeAndMessage()
        {
            ServiceResult<int> result = ServiceResult<int>.Failure(ServiceErrorCodes.NotFound, "Not found.");

            Assert.IsFalse(result.GetIsSuccess());
            Assert.AreEqual("NotFound", result.GetErrorCode());
            Assert.AreEqual("Not found.", result.GetMessage());
        }

        // SV03: asking a failed result for its value -> error
        [TestMethod]
        public void SV03_Failure_GetValue_Throws()
        {
            ServiceResult<int> result = ServiceResult<int>.Failure(ServiceErrorCodes.NotFound, "Not found.");

            TestHelpers.AssertThrows<InvalidOperationException>(() => result.GetValue());
        }

        // SV04: a failure with an empty error code -> error
        [TestMethod]
        public void SV04_Failure_EmptyCode_Throws()
        {
            TestHelpers.AssertThrows<ArgumentException>(() => ServiceResult<int>.Failure("", "Message."));
        }
    }
}
