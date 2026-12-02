// Origin: written for this project. It is not part of upstream Metalnem/noise.
// Why: regression tests for known vulnerability patterns in Noise libraries, and for the fixes made to the
// copied library: Rekey() and failed libsodium calls (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).
// Modernized (NM-01, NM-03, NM-04): why, where, how and the original code are in ../MODERNIZATION.md.

using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace Noise.Tests;

// Targets the specific CVE patterns known to have hit other Noise implementations
// (flynn/noise CVE-2021-4239, noise-java CVE-2020-25021/22/23), against our fork.
public class SecurityHardeningTest
{
	private const string ProtocolName = "Noise_XX_25519_ChaChaPoly_SHA256";

	private static (ITransport init, ITransport resp) CompleteHandshake()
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
		tampered[^1] ^= 0xFF;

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
		int ctLen = initTransport.WriteMessage([], buf);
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
		Assert.Throws<InvalidOperationException>(cipher.Rekey);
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

	// FR-001-13. The u-coordinates of low order, little-endian: 0, 1, two points of order 8, p-1, p and p+1.
	[Theory]
	[InlineData("0000000000000000000000000000000000000000000000000000000000000000")]
	[InlineData("0100000000000000000000000000000000000000000000000000000000000000")]
	[InlineData("e0eb7a7c3b41b8ae1656e3faf19fc46ada098deb9c32b1fd866205165f49b800")]
	[InlineData("5f9c95bca3508c24b1d0b1559c83ef5b04445cc4581c8e86d8224eddd09f1157")]
	[InlineData("ecffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff7f")]
	[InlineData("edffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff7f")]
	[InlineData("eeffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff7f")]
	public void DhRejectsALowOrderPublicKey(string publicKey)
	{
		var dh = new Curve25519();
		using var keyPair = dh.GenerateKeyPair();

		Assert.Throws<CryptographicException>(() => dh.Dh(keyPair, Convert.FromHexString(publicKey), new byte[dh.DhLen]));
	}

	// FR-001-13, valid side: the neighbours of the rejected values 1, p-1 and p+1, and the base point 9.
	[Theory]
	[InlineData("0200000000000000000000000000000000000000000000000000000000000000")]
	[InlineData("ebffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff7f")]
	[InlineData("efffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff7f")]
	[InlineData("0900000000000000000000000000000000000000000000000000000000000000")]
	public void DhAcceptsAPublicKeyThatIsNotOfLowOrder(string publicKey)
	{
		var dh = new Curve25519();
		using var keyPair = dh.GenerateKeyPair();
		var sharedKey = new byte[dh.DhLen];

		dh.Dh(keyPair, Convert.FromHexString(publicKey), sharedKey);

		Assert.NotEqual(new byte[dh.DhLen], sharedKey);
	}

	// FR-001-13 at the untrusted boundary. The first XX message is only the initiator's ephemeral key, so the
	// responder meets it in the first DH operation, while writing the second message.
	[Fact]
	public void HandshakeFailsOnALowOrderEphemeralKey()
	{
		using var responder = CreateResponderAfterFirstMessage(new byte[32]);

		Assert.Throws<CryptographicException>(() => responder.WriteMessage(default, new byte[Protocol.MaxMessageLength]));
	}

	[Fact]
	public void HandshakeContinuesWithAnOrdinaryEphemeralKey()
	{
		var basePoint = new byte[32];
		basePoint[0] = 9;
		using var responder = CreateResponderAfterFirstMessage(basePoint);

		var (written, _, _) = responder.WriteMessage(default, new byte[Protocol.MaxMessageLength]);

		Assert.True(written > 0);
	}

	// FR-001-13: libsodium returns 0 on success.
	[Fact]
	public void ThrowIfFailureAcceptsZero()
	{
		Assert.Null(Record.Exception(() => Exceptions.ThrowIfFailure(0, "function")));
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(1)]
	public void ThrowIfFailureRejectsAnyOtherResult(int result)
	{
		Assert.Throws<CryptographicException>(() => Exceptions.ThrowIfFailure(result, "function"));
	}

	// FR-001-14: setting the nonce directly can repeat a nonce, so a call must not compile.
	[Fact]
	public void SettingTheNonceDirectlyIsABuildError()
	{
		var method = typeof(CipherState<ChaCha20Poly1305>).GetMethod("SetNonce");

		var obsolete = Assert.Single(method.GetCustomAttributes<ObsoleteAttribute>());
		Assert.True(obsolete.IsError);
	}

	private static IHandshakeState CreateResponderAfterFirstMessage(byte[] initiatorEphemeralKey)
	{
		var staticKey = new byte[32];
		RandomNumberGenerator.Fill(staticKey);
		var responder = Protocol.Parse(ProtocolName.AsSpan()).Create(false, default, staticKey);

		responder.ReadMessage(initiatorEphemeralKey, new byte[Protocol.MaxMessageLength]);

		return responder;
	}
}
