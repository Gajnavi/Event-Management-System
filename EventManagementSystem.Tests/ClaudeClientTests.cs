using System;
using System.Linq;
using System.Net.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
	using EventManagementSystem.Agent;

	// Tests for the AI connection settings (6). No database, no internet.

	[TestClass]
	[DoNotParallelize]
	public class ClaudeClientTests
	{
		private string savedKey, savedToken, savedModel;

		[TestInitialize]
		public void Save()
		{
			savedKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
			savedToken = Environment.GetEnvironmentVariable("ANTHROPIC_AUTH_TOKEN");
			savedModel = Environment.GetEnvironmentVariable("EMS_AI_MODEL");
		}

		[TestCleanup]
		public void Restore()
		{
			Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", savedKey);
			Environment.SetEnvironmentVariable("ANTHROPIC_AUTH_TOKEN", savedToken);
			Environment.SetEnvironmentVariable("EMS_AI_MODEL", savedModel);
		}

		// AIC01: no key and no token -> not configured (the AI pages should stay switched off)
		[TestMethod]
		public void AIC01_NoKey_NotConfigured()
		{
			Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", null);
			Environment.SetEnvironmentVariable("ANTHROPIC_AUTH_TOKEN", null);

			Assert.IsFalse(ClaudeClient.IsConfigured());
			Assert.IsFalse(new ClaudeClient().HasCredentials());
		}

		// AIC02: a key is set -> configured
		[TestMethod]
		public void AIC02_KeySet_Configured()
		{
			Environment.SetEnvironmentVariable("ANTHROPIC_API_KEY", "test-key");

			Assert.IsTrue(ClaudeClient.IsConfigured());
		}

		// AIC03: no EMS_AI_MODEL -> the default model is used
		[TestMethod]
		public void AIC03_NoModelSetting_UsesDefault()
		{
			Environment.SetEnvironmentVariable("EMS_AI_MODEL", null);

			Assert.AreEqual(ClaudeClient.DefaultModel, ClaudeClient.GetModel());
		}

		// AIC04: EMS_AI_MODEL with spaces round it -> used, spaces removed
		[TestMethod]
		public void AIC04_ModelSetting_UsedAndTrimmed()
		{
			Environment.SetEnvironmentVariable("EMS_AI_MODEL", "  my-model  ");

			Assert.AreEqual("my-model", ClaudeClient.GetModel());
		}

		// AIC05: with an API key -> sent as x-api-key, with the API version, to the right address
		[TestMethod]
		public void AIC05_CreateRequest_WithKey_Headers()
		{
			using (HttpRequestMessage request = ClaudeClient.CreateRequest("{}", "k123", null))
			{
				Assert.AreEqual(ClaudeClient.Endpoint, request.RequestUri.ToString());
				Assert.AreEqual(HttpMethod.Post, request.Method);
				Assert.AreEqual("k123", request.Headers.GetValues("x-api-key").Single());
				Assert.AreEqual(ClaudeClient.ApiVersion, request.Headers.GetValues("anthropic-version").Single());
				Assert.IsFalse(request.Headers.Contains("Authorization"));
			}
		}

		// AIC06: with only a token -> sent as "Authorization: Bearer ...", no x-api-key
		[TestMethod]
		public void AIC06_CreateRequest_WithToken_Bearer()
		{
			using (HttpRequestMessage request = ClaudeClient.CreateRequest("{}", null, "tok"))
			{
				Assert.AreEqual("Bearer tok", request.Headers.GetValues("Authorization").Single());
				Assert.IsFalse(request.Headers.Contains("x-api-key"));
			}
		}
	}
}
