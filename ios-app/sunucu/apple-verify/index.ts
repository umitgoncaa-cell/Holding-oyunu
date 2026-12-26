// App Store satın alma doğrulaması: iPhone uygulamasından gelen Apple imzalı alım denetlenir,
// geçerliyse v2.fulfill_purchase ile (alım başına bir kez) ödül verilir. Google Play akışından (play-verify) bağımsızdır.
import { createClient } from 'npm:@supabase/supabase-js@2';
import { AppleError, checkTx, verifyJws } from './apple.ts';

const CORS = {
  'Access-Control-Allow-Origin': '*',
  'Access-Control-Allow-Headers': 'authorization, x-client-info, apikey, content-type',
  'Access-Control-Allow-Methods': 'POST, OPTIONS',
};
const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { ...CORS, 'Content-Type': 'application/json' } });

Deno.serve(async (req) => {
  if (req.method === 'OPTIONS') return new Response('ok', { headers: CORS });
  if (req.method !== 'POST') return json({ error: 'Yalnızca POST' }, 405);
  try {
    const url = Deno.env.get('SUPABASE_URL')!;
    const userClient = createClient(url, Deno.env.get('SUPABASE_ANON_KEY')!, {
      global: { headers: { Authorization: req.headers.get('Authorization') ?? '' } },
    });
    const { data: { user } } = await userClient.auth.getUser();
    if (!user) return json({ error: 'Giriş gerekli' }, 401);

    const { productId, jws } = await req.json().catch(() => ({}));
    if (typeof productId !== 'string' || typeof jws !== 'string' || !productId || productId.length > 60 || jws.length < 100 || jws.length > 20000) {
      return json({ error: 'Geçersiz istek' }, 400);
    }
    const tx = await verifyJws(jws);
    checkTx(tx, user.id, productId);

    const admin = createClient(url, Deno.env.get('SUPABASE_SERVICE_ROLE_KEY')!, { db: { schema: 'v2' } });
    const token = 'apple:' + tx.transactionId;
    const { data: prev, error: pe } = await admin.from('purchases').select('player_id').eq('purchase_token', token).maybeSingle();
    if (pe) throw pe;
    if (prev) {
      if (prev.player_id !== user.id) return json({ error: 'Bu satın alma başka bir hesaba ait' }, 409);
      return json({ status: 'already_fulfilled' });
    }
    const { data: prod, error: de } = await admin.from('store_products').select('id').eq('id', productId).maybeSingle();
    if (de) throw de;
    if (!prod) return json({ error: 'Ürün bulunamadı' }, 400);

    const { data: done, error } = await admin.rpc('fulfill_purchase', {
      p_player: user.id, p_product: productId, p_platform: 'app_store', p_token: token, p_order: token,
      // Apple fiyatı binde bir birimle verir; mikro birim için 1000 ile çarpılır
      p_micros: Number.isFinite(tx.price) ? Math.round(Number(tx.price) * 1000) : null, p_currency: tx.currency ?? null,
      p_raw: { ...tx, testPurchase: tx.environment === 'Sandbox' },
    });
    if (error) throw error;
    return json(done ?? { status: 'fulfilled' });
  } catch (e) {
    if (e instanceof AppleError) return json({ error: e.message }, e.status);
    console.error(e);
    return json({ error: 'Satın alma doğrulanırken bir hata oluştu' }, 500);
  }
});
