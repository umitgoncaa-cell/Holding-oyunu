// App Store imzalı satın alma (JWS) doğrulaması. Yalnızca imza ve içerik denetler; veritabanına dokunmaz.
import * as x509 from 'npm:@peculiar/x509@1.12.3';

// Apple Root CA - G3 (SHA-256), Apple'ın yayımladığı güven deposu listesinden
export const APPLE_ROOT = '63343abfb89a6a03ebb57e9b3f5fa7be7c4f5c756f3017b3a8c488c3653e9179';
export const BUNDLE = 'com.umitgonca.holdingarenasi';
const OID_LEAF = '1.2.840.113635.100.6.11.1', OID_INTER = '1.2.840.113635.100.6.2.1';

export class AppleError extends Error { constructor(m: string, public status = 402) { super(m); } }
const bad = () => new AppleError('Satın alma App Store tarafından doğrulanamadı');
const bytes = (s: string) => Uint8Array.from(atob(s.replace(/-/g, '+').replace(/_/g, '/')), (c) => c.charCodeAt(0));
const hex = (b: ArrayBuffer) => [...new Uint8Array(b)].map((x) => x.toString(16).padStart(2, '0')).join('');

export type Tx = { transactionId: string; productId: string; bundleId: string; appAccountToken?: string; environment: string; price?: number; currency?: string; storefront?: string; quantity?: number; signedDate?: number; revocationDate?: number };

export async function verifyJws(jws: string, rootFp = APPLE_ROOT): Promise<Tx> {
  try {
    const parts = jws.split('.');
    if (parts.length !== 3) throw bad();
    const head = JSON.parse(new TextDecoder().decode(bytes(parts[0])));
    if (head.alg !== 'ES256' || !Array.isArray(head.x5c) || head.x5c.length !== 3) throw bad();
    const [leaf, inter, root] = head.x5c.map((c: string) => new x509.X509Certificate(bytes(c)));
    if (hex(await crypto.subtle.digest('SHA-256', root.rawData)) !== rootFp) throw bad();
    const tx = JSON.parse(new TextDecoder().decode(bytes(parts[1]))) as Tx;
    const at = new Date(Number(tx.signedDate));
    if (isNaN(+at) || +at > Date.now() + 300_000) throw bad();
    for (const c of [leaf, inter, root]) if (at < c.notBefore || at > c.notAfter) throw bad();
    if (!leaf.getExtension(OID_LEAF) || !inter.getExtension(OID_INTER)) throw bad();
    const bc = inter.getExtension(x509.BasicConstraintsExtension);
    if (!bc || !bc.ca) throw bad();
    if (leaf.issuer !== inter.subject || inter.issuer !== root.subject) throw bad();
    if (!(await inter.verify({ publicKey: root.publicKey, signatureOnly: true }))) throw bad();
    if (!(await leaf.verify({ publicKey: inter.publicKey, signatureOnly: true }))) throw bad();
    const key = await crypto.subtle.importKey('spki', leaf.publicKey.rawData, { name: 'ECDSA', namedCurve: 'P-256' }, false, ['verify']);
    const ok = await crypto.subtle.verify({ name: 'ECDSA', hash: 'SHA-256' }, key, bytes(parts[2]), new TextEncoder().encode(parts[0] + '.' + parts[1]));
    if (!ok) throw bad();
    return tx;
  } catch (e) { throw e instanceof AppleError ? e : bad(); }
}

export function checkTx(tx: Tx, userId: string, productId: string) {
  if (tx.bundleId !== BUNDLE || tx.productId !== productId || !/^\d{1,30}$/.test(String(tx.transactionId ?? ''))) throw bad();
  if (tx.environment !== 'Production' && tx.environment !== 'Sandbox') throw bad();
  if (tx.revocationDate) throw new AppleError('Bu satın alma iade edilmiş');
  if (String(tx.appAccountToken ?? '').toLowerCase() !== userId.toLowerCase()) throw new AppleError('Bu satın alma başka bir hesaba ait', 409);
}
