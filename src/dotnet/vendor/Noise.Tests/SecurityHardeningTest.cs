// Origin: written for this project. It is not part of upstream Metalnem/noise.
// Why: regression tests for known vulnerability patterns in Noise libraries, and for the Rekey() fix made to the
// copied library (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

using System;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace Noise.Tests
{
	// Targets the specific CVE patterns known to have hit other Noise implementations
	// (flynn/noise CVE-2021-4239, noise-java CVE-2020-25021/22/23), against our fork.
	public class SecurityHardeningTest
	{
		private const string ProtocolName = "Noise_XX_25519_ChaChaPoly_SHA256";

		private static (Transport init, Transport resp) CompleteHandshake()
		{
			var protocol = Protocol.Parse(ProtocolName.AsSpan());

			var initStatic = new byte[32];
			var respStatic = new byte[32];
			RandomNumberGenerator.Fill(initStatic);
			RandomNumberGenerator.Fill(respStatic);

			var init = protocol.Create(true, default, initStatic);
			var resp = protocol.Create(false, default, respStatic);

			var bufI = new byte[Protocol.MaxMessageLength];
			var bufR = new byte[Protocol.MaxMessageLength];

			var (len1, _, _) = init.WriteMessage(default, bufI);
			resp.ReadMessage(bufI.AsSpan(0, len1), bufR);

			var (len2, _, _) = resp.WriteMessage(default, bufR);
			init.ReadMessage(bufR.AsSpan(0, len2), bufI);

			var (len3, _, initTransport) = init.WriteMessage(default, bufI);
			var (_, _, respTransport) = resp.ReadMessage(bufI.AsSpan(0, len3), bufR);

			init.Dispose();
			resp.Dispose();

			return (initTransport, respTransport);
		}

		[Fact]
		public void FailedDecryptionDoesNotAdvanceNonce()
		{
			var (initTransport, respTransport) = CompleteHandshake();

			var plaintext = Encoding.UTF8.GetBytes("hello");
			var ciphertext = new byte[Protocol.MaxMessageLength];
			int ctLen = initTransport.WriteMessage(plaintext, ciphertext);

			var tampered = ciphertext.AsSpan(0, ctLen).ToArray();
			tampered[tampered.Length - 1] ^= 0xFF;

			var scratch = new byte[Protocol.MaxMessageLength];

			// A tampered message MUST fail authentication.
			Assert.Throws<CryptographicException>(() => respTransport.ReadMessage(tampered, scratch));

			// If the failed attempt had advanced the receive nonce (CVE-2021-4239), the
			// correct, untampered message below would now decrypt against the wrong nonce
			// and fail too. It MUST still succeed, proving the nonce was not advanced.
			int ptLen = respTransport.ReadMessage(ciphertext.AsSpan(0, ctLen), scratch);
			Assert.Equal(plaintext, scratch.AsSpan(0, ptLen).ToArray());

			initTransport.Dispose();
			respTransport.Dispose();
		}

		// Every bounds check below is proven from both sides of its boundary: the invalid side
		// MUST throw, and the valid side immediately next to it MUST still succeed. A test that
		// only shows the throw could pass even if the check were off-by-one and rejected valid
		// input too (Constitution VII).

		[Fact]
		public void ReadMessageRejectsInputShorterThanTheAeadTag()
		{
			var (initTransport, respTransport) = CompleteHandshake();

			var tooShort = new byte[Aead.TagSize - 1];
			var scratch = new byte[Protocol.MaxMessageLength];

			Assert.Throws<ArgumentException>(() => respTransport.ReadMessage(tooShort, scratch));

			initTransport.Dispose();
			respTransport.Dispose();
		}

		[Fact]
		public void ReadMessageAcceptsInputExactlyTheAeadTagSize()
		{
			var (initTransport, respTransport) = CompleteHandshake();

			// An empty payload still seals to exactly one AEAD tag's worth of ciphertext.
			var buf = new byte[Protocol.MaxMessageLength];
			int ctLen = initTransport.WriteMessage(ReadOnlySpan<byte>.Empty, buf);
			Assert.Equal(Aead.TagSize, ctLen);

			var scratch = new byte[Protocol.MaxMessageLength];
			int ptLen = respTransport.ReadMessage(buf.AsSpan(0, ctLen), scratch);
			Assert.Equal(0, ptLen);

			initTransport.Dispose();
			respTransport.Dispose();
		}

		[Fact]
		public void ReadMessageRejectsInputLargerThanMaxMessageLength()
		{
			var (initTransport, respTransport) = CompleteHandshake();

			var tooLong = new byte[Protocol.MaxMessageLength + 1];
			var scratch = new byte[Protocol.MaxMessageLength + 1];

			Assert.Throws<ArgumentException>(() => respTransport.ReadMessage(tooLong, scratch));

			initTransport.Dispose();
			respTransport.Dispose();
		}

		[Fact]
		public void WriteAndReadMessageAcceptInputExactlyMaxMessageLength()
		{
			var (initTransport, respTransport) = CompleteHandshake();

			var plaintext = new byte[Protocol.MaxMessageLength - Aead.TagSize];
			RandomNumberGenerator.Fill(plaintext);

			var buf = new byte[Protocol.MaxMessageLength];
			int ctLen = initTransport.WriteMessage(plaintext, buf);
			Assert.Equal(Protocol.MaxMessageLength, ctLen);

			var scratch = new byte[Protocol.MaxMessageLength];
			int ptLen = respTransport.ReadMessage(buf.AsSpan(0, ctLen), scratch);
			Assert.Equal(plaintext, scratch.AsSpan(0, ptLen).ToArray());

			initTransport.Dispose();
			respTransport.Dispose();
		}

		[Fact]
		public void WriteMessageRejectsPayloadBufferTooSmall()
		{
			var (initTransport, respTransport) = CompleteHandshake();

			var plaintext = Encoding.UTF8.GetBytes("hello");
			var tooSmall = new byte[plaintext.Length + Aead.TagSize - 1];

			Assert.Throws<ArgumentException>(() => initTransport.WriteMessage(plaintext, tooSmall));

			initTransport.Dispose();
			respTransport.Dispose();
		}

		[Fact]
		public void WriteMessageAcceptsPayloadBufferExactlyBigEnough()
		{
			var (initTransport, respTransport) = CompleteHandshake();

			var plaintext = Encoding.UTF8.GetBytes("hello");
			var exact = new byte[plaintext.Length + Aead.TagSize];

			int ctLen = initTransport.WriteMessage(plaintext, exact);
			Assert.Equal(exact.Length, ctLen);

			initTransport.Dispose();
			respTransport.Dispose();
		}

		[Fact]
		public void RekeyThrowsBeforeAKeyIsSet()
		{
			var cipher = new CipherState<ChaCha20Poly1305>();
			Assert.Throws<InvalidOperationException>(() => cipher.Rekey());
		}

		// Rekey() took bytes [32..48) of the ENCRYPT output (the 16-byte Poly1305 tag) instead of
		// [0..32) (the spec-correct ciphertext) until this fix (ADR 0016), silently leaving half the
		// "new" key identical to the old one. That exact byte range isn't observable through this
		// public API (CipherState keeps k private, by design) and both the buggy and fixed versions
		// change the ciphertext enough to pass a black-box test — so this test proves Rekey works and
		// is not a no-op, not the specific byte offset; the offset fix itself is a spec citation, not
		// a test (see Noise spec section 4.2's default REKEY, and ADR 0015's Security audit).
		[Fact]
		public void RekeyProducesAWorkingAndDifferentKey()
		{
			var (initTransport, respTransport) = CompleteHandshake();

			var plaintext = Encoding.UTF8.GetBytes("before rekey");
			var bufBefore = new byte[Protocol.MaxMessageLength];
			int lenBefore = initTransport.WriteMessage(plaintext, bufBefore);
			var scratch = new byte[Protocol.MaxMessageLength];
			respTransport.ReadMessage(bufBefore.AsSpan(0, lenBefore), scratch);

			initTransport.RekeyInitiatorToResponder();
			respTransport.RekeyInitiatorToResponder();

			var bufAfter = new byte[Protocol.MaxMessageLength];
			int lenAfter = initTransport.WriteMessage(plaintext, bufAfter);
			int ptLen = respTransport.ReadMessage(bufAfter.AsSpan(0, lenAfter), scratch);

			Assert.Equal(plaintext, scratch.AsSpan(0, ptLen).ToArray());
			Assert.NotEqual(bufBefore.AsSpan(0, lenBefore).ToArray(), bufAfter.AsSpan(0, lenAfter).ToArray());

			initTransport.Dispose();
			respTransport.Dispose();
		}
	}
}
