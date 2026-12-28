"""The OpenAI image API as a paid art engine: request checks, cost, the spending cap and the call itself.

Used by scripts/generate-art.py for requests with "engine": "openai". Nothing here runs on the graphics card: every image is
made on OpenAI's servers and **paid for per image** from the owner's prepaid credit. The key comes from the OPENAI_API_KEY
environment variable only; it is never written to a file, a record or a report, and any key-like text in an error is
blanked out before it is shown.

A request without references is a plain generation; one with references (up to MAX_REFERENCES) is an edit, the route for
"the north body, turned a quarter: fix the light". A reference is a path, or {"image": path, "role": "what it is for"}; the
role goes into the record and should be named in the prompt ("Image 1 is ..."). **Only our own art may be sent**: a reference
outside the roots the caller allows (our assets, our mods' textures, the owner's picks) is refused before anything is sent,
because the game's textures and other authors' art may never be uploaded to a provider (the Phobos Ostranauts rule, kept
here; docs/development/paid-image-generation-rules.md). The API has no seed, so a request's "seeds" are attempt numbers
that name the files; running the same attempt again gives a different picture.

Figures and sources (read 8 November 2026; they move, so re-read before trusting a cost):
- Request fields, sizes and response: OpenAI's API reference, https://developers.openai.com/api/reference/resources/images
- Token prices: OpenAI's pricing page, https://developers.openai.com/api/docs/pricing (standard tier; read again on 4 December 2026,
  the same for all three models).
- Per-image estimates for gpt-image-2: OpenAI's image generation guide,
  https://developers.openai.com/api/docs/guides/image-generation, read through a summary rather than the page's own words, so
  unverified. The 2.6 models' come from what our own pictures cost (see GRIDS). Both are only the cap's look-ahead; the cost
  recorded for each image is worked out from the token counts the API returns.
"""
import base64
import json
from pathlib import Path
import re
import struct
import time
import urllib.error
import urllib.request
import uuid

API = 'https://api.openai.com/v1'
# The model since 4 December 2026 ("Whichever one you suggest we should migrate towards", the owner): OpenAI ends gpt-image-2 on
# 10 February 2027 and names two equal replacements at the same prices, Sunburst "where editing precision matters most". Ours are
# nearly always drawn after references, so it is the agent's choice, for the owner's eye to confirm on its first pictures. A request may
# name another of these as its "model".
MODEL = 'gpt-image-2.6-sunburst'
FLARE = 'gpt-image-2.6-flare'
MODELS = (MODEL, FLARE, 'gpt-image-2')
KEY_VARIABLE = 'OPENAI_API_KEY'
SERVICE = 'OpenAI'
TERMS_READ = '2026-11-08'
TERMS_NOTE = ('OpenAI Services Agreement, sections 4.1 and 4.4, as recorded in the Phobos Ostranauts repository on 2026-10-07 and '
              'summarised again on ' + TERMS_READ + ': API customers own Output, OpenAI assigns any rights it has, and Output may '
              'not be unique; no use of Output to build competing models. Dated secondary records: the openai.com page refuses '
              'automated reads, so the owner confirms the current text.')

QUALITIES = ('low', 'medium', 'high')
BACKGROUNDS = ('auto', 'opaque', 'transparent')  # transparent was a preview feature on gpt-image-2 (API reference).
MODERATION = ('auto', 'low')
MAX_REFERENCES = 16      # "For GPT image models, you can provide up to 16 images" (API reference).
SIZE_STEP = 16           # Width and height must both be divisible by 16 (API reference, and the API's own refusal).
MAX_ASPECT = 3           # Aspect ratio between 1:3 and 3:1 (API reference).
MAX_EDGE = 3840          # Maximum supported resolution 3840x2160 (API reference).
MAX_PIXELS = 3840 * 2160
REFERENCE_SUFFIXES = ('.png', '.jpg', '.jpeg', '.webp')

# US dollars per million tokens, standard tier (pricing page). Text output has no price listed, so output is all charged at
# the image rate, which can only overstate the cost.
PRICE_PER_MILLION = {'text_input': 5.00, 'image_input': 8.00, 'image_output': 30.00}

# The cap's look-ahead: the most one picture should cost, counted before it is asked for.
#
# How many tokens a picture is written in follows from its size and a grid for its quality: output_tokens() below, the count
# D'thorga Companion uses too. With grids of 48 (medium) and 96 (high) it gives the exact count of all 784 gpt-image-2 pictures we
# have a record of, in 33 sizes and qualities. The 2.6 models write far less at high. Sunburst's grids here are the smallest whole
# numbers that cover every picture it made for us by 28 December 2026: 58 with OpenAI's own counts, and 42 more the Companion paid for,
# of which it keeps only the sum.
#   high     1024x1024 1756 tokens, 1536x1024 1372: a grid of 48 exactly.
#   medium   1024x1024 1449 tokens, 1024x1536 1132, 1536x1536 2073: a grid of 44 gives 1476, 1140 and 2110. The Companion's sums at
#            1536x2048 and 3840x1280 fit it too.
#   low      never asked for; counted as medium, on the assumption that low is never the dearer.
# Flare has made nothing for us, so it is counted at 96, the largest grid any of our records shows. Put its own here once it has some.
GRIDS = {MODEL: {'low': 44, 'medium': 44, 'high': 48}, FLARE: {'low': 96, 'medium': 96, 'high': 96}}
REFERENCE_TOKENS = 1536            # The most any one reference was read as, in 842 records; a smaller picture is read as less.
CHARACTERS_PER_TOKEN = 4           # Our prompts ran to 4.0 to 4.7 characters a token.
# Authored: half as much again on top of all of it. No picture so far has cost more than about two thirds of its ceiling.
SAFETY_MARGIN = 1.5

# gpt-image-2 keeps the guide's figures (unverified, see above) until OpenAI ends it on 10 February 2027: US dollars at 1024x1024, and
# less at 1024x1536. The highest per quality is used, scaled up by pixels for anything larger than 1024x1536. Each reference adds an
# authored allowance of 6,000 image-input tokens (US$0.048), an overstatement on purpose.
ESTIMATE_GPT_IMAGE_2 = {'low': 0.006, 'medium': 0.053, 'high': 0.211}
ESTIMATE_BASE_PIXELS = 1024 * 1536
REFERENCE_TOKEN_ALLOWANCE = 6000

TIMEOUT_SECONDS = 600              # One image can take a minute or two; a timed-out call may still be billed.
RETRY_DELAYS_SECONDS = (15, 60)    # For rate limits and server errors only (authored).
RETRYABLE_STATUS = (429, 500, 502, 503, 504)
FATAL_CODES = ('insufficient_quota', 'billing_hard_limit_reached', 'invalid_api_key', 'organization_verification_required')
KEY_PATTERN = re.compile(r'sk-[A-Za-z0-9_\-*.]{4,}')


class ApiError(RuntimeError):
    """A refusal or failure from the API. fatal means no later image can succeed either (no credit, a bad key, an account
    check), so the run ends instead of spending its failures one by one."""

    def __init__(self, message, status=None, code=None, fatal=False):
        super().__init__(message)
        self.status, self.code, self.fatal = status, code, fatal
        # Set by an engine whose service may charge for a request that was accepted and then failed (fal). A call that was
        # never answered (status None) is always counted against the cap, whatever this says.
        self.maybe_billed = False


def redact(text):
    """Blank out anything shaped like an API key, so an error message can be printed and saved safely."""
    return KEY_PATTERN.sub('sk-[hidden]', str(text))


def model_of(req):
    """The OpenAI model a request is for: its own, or the one in use."""
    return req.get('model', MODEL)


def settings(req):
    """The request's API settings with their defaults: quality medium (the plan's choice), background and moderation left
    to the API unless the request names them."""
    return {'quality': req.get('quality', 'medium'), 'background': req.get('background'), 'moderation': req.get('moderation')}


def describe(req):
    """The request's settings in a few words, for a dry run."""
    return f'{settings(req)["quality"]} quality'


def reference_paths(req):
    """The reference images of a request, as written (strings or {"image", "role"} entries)."""
    return [ref.get('image', '') if isinstance(ref, dict) else ref for ref in req.get('references', [])]


def reference_roles(req):
    """What each reference is for, in order; None where the request gives no role."""
    return [ref.get('role') if isinstance(ref, dict) else None for ref in req.get('references', [])]


def outside_own_art(path, allowed_roots):
    """Whether a reference lies outside every root of our own art, and so may not be sent to a provider."""
    resolved = Path(path).resolve()
    return not any(resolved.is_relative_to(Path(root).resolve()) for root in allowed_roots)


def request_problems(req, allowed_roots=None, root=None):
    """Everything the API would refuse about a request, found before any money is spent, plus what our own rules refuse:
    a reference outside allowed_roots (resolved against root when relative) is never sent."""
    problems = []
    name = req.get('name', '?')
    width, height = req.get('width'), req.get('height')
    if not isinstance(width, int) or not isinstance(height, int) or width <= 0 or height <= 0:
        return [f'{name}: width and height must be whole numbers above 0']
    if width % SIZE_STEP or height % SIZE_STEP:
        problems.append(f'{name}: {width}x{height} is refused: width and height must both divide by {SIZE_STEP}')
    if max(width, height) > MAX_ASPECT * min(width, height):
        problems.append(f'{name}: {width}x{height} is refused: the shape must lie between 1:{MAX_ASPECT} and {MAX_ASPECT}:1')
    if max(width, height) > MAX_EDGE or width * height > MAX_PIXELS:
        problems.append(f'{name}: {width}x{height} is refused: the largest size is {MAX_EDGE}x2160')
    chosen = settings(req)
    if chosen['quality'] not in QUALITIES:
        problems.append(f'{name}: quality {chosen["quality"]!r} is not one of {", ".join(QUALITIES)}')
    if chosen['background'] is not None and chosen['background'] not in BACKGROUNDS:
        problems.append(f'{name}: background {chosen["background"]!r} is not one of {", ".join(BACKGROUNDS)}')
    if chosen['moderation'] is not None and chosen['moderation'] not in MODERATION:
        problems.append(f'{name}: moderation {chosen["moderation"]!r} is not one of {", ".join(MODERATION)}')
    references = reference_paths(req)
    if len(references) > MAX_REFERENCES:
        problems.append(f'{name}: {len(references)} references; the API takes at most {MAX_REFERENCES}')
    for ref in req.get('references', []):
        if isinstance(ref, dict) and ('image' not in ref or set(ref) - {'image', 'role'}):
            problems.append(f'{name}: a reference entry needs "image" and may have "role", nothing else')
    for ref in references:
        if not str(ref).lower().endswith(REFERENCE_SUFFIXES):
            problems.append(f'{name}: reference {ref} is not a PNG, JPEG or WebP file')
        elif allowed_roots is not None:
            path = Path(ref) if Path(ref).is_absolute() or root is None else Path(root) / ref
            if outside_own_art(path, allowed_roots):
                problems.append(f'{name}: reference {ref} is outside our own art, so it may not be sent to a paid service '
                                "(the game's textures and other authors' art stay on this PC)")
    if model_of(req) not in MODELS:
        problems.append(f'{name}: model {model_of(req)!r} is not one of {", ".join(MODELS)}')
    for unused in ('init', 'lora', 'steps', 'cfg'):
        if unused in req:
            problems.append(f'{name}: {unused!r} is a local-engine setting the OpenAI engine cannot use')
    if not req.get('prompt'):
        problems.append(f'{name}: the OpenAI engine needs a prompt')
    return problems


def output_tokens(width, height, grid):
    """How many tokens a picture of this size is written in, for its quality's grid (see GRIDS): the grid's squares along the long edge,
    as many along the short one as its share of the long one, and more of them the more pixels there are."""
    short = round(grid * min(width, height) / max(width, height))        # A half goes to the even number, as OpenAI's own counts do.
    return -(-grid * short * (2_000_000 + width * height) // 4_000_000)  # Rounded up.


def estimate_usd(req):
    """The most one image of this request should cost, for the cap's look-ahead (see GRIDS and SAFETY_MARGIN)."""
    model, quality = model_of(req), settings(req)['quality']
    references = len(reference_paths(req))
    words = len(req.get('prompt') or '') / CHARACTERS_PER_TOKEN * PRICE_PER_MILLION['text_input'] / 1e6
    if model == 'gpt-image-2':
        scale = max(1.0, req['width'] * req['height'] / ESTIMATE_BASE_PIXELS)
        return ESTIMATE_GPT_IMAGE_2.get(quality, ESTIMATE_GPT_IMAGE_2['high']) * scale + words + \
            references * REFERENCE_TOKEN_ALLOWANCE * PRICE_PER_MILLION['image_input'] / 1e6
    grids = GRIDS.get(model, GRIDS[FLARE])  # A model or quality it doesn't know is refused elsewhere, and priced at the dearest here.
    written = output_tokens(req['width'], req['height'], grids.get(quality, max(grids.values())))
    return SAFETY_MARGIN * (written * PRICE_PER_MILLION['image_output'] / 1e6 + words
                            + references * REFERENCE_TOKENS * PRICE_PER_MILLION['image_input'] / 1e6)


def cost_usd(usage):
    """What an image cost, from the token counts the API returned; None if it returned none."""
    if not usage:
        return None
    details = usage.get('input_tokens_details') or {}
    text_in = details.get('text_tokens')
    image_in = details.get('image_tokens')
    if text_in is None and image_in is None:  # No split given: charge all input at the dearer image rate.
        text_in, image_in = 0, usage.get('input_tokens', 0)
    output = usage.get('output_tokens', 0)
    return (float(text_in or 0) * PRICE_PER_MILLION['text_input'] + float(image_in or 0) * PRICE_PER_MILLION['image_input']
            + float(output) * PRICE_PER_MILLION['image_output']) / 1e6


class Budget:
    """The run's spending cap in US dollars. An image is only asked for when what is already spent plus that image's
    estimate stays within the cap, so the cap is never passed on the estimate's terms."""

    def __init__(self, max_usd):
        if max_usd is None or max_usd <= 0:
            raise ValueError('a paid run needs a spending cap above 0 (--max-usd)')
        self.max_usd = float(max_usd)
        self.spent_usd = 0.0
        self.images = 0

    def refusal(self, estimate):
        """Why the next image must not be asked for, or None."""
        if self.spent_usd + estimate > self.max_usd:
            return (f'the next image could cost up to US${estimate:.3f}, which would pass the US${self.max_usd:.2f} cap '
                    f'(US${self.spent_usd:.3f} spent so far)')
        return None

    def add(self, usd):
        self.spent_usd += usd
        self.images += 1


def generation_body(req):
    """The JSON body for a plain generation."""
    chosen = settings(req)
    body = {'model': model_of(req), 'prompt': req['prompt'], 'size': f'{req["width"]}x{req["height"]}', 'quality': chosen['quality'],
            'n': 1, 'output_format': 'png'}
    for key in ('background', 'moderation'):
        if chosen[key] is not None:
            body[key] = chosen[key]
    return body


def edit_form(req, references):
    """The multipart body for an edit: the same fields as a generation, plus each reference as an image[] file, in order, so
    the prompt can say "the first image" and "the second image". references: (file name, bytes) pairs."""
    fields = {key: str(value) for key, value in generation_body(req).items()}
    boundary = f'phobos-{uuid.uuid4().hex}'
    parts = []
    for key, value in fields.items():
        parts.append(f'--{boundary}\r\nContent-Disposition: form-data; name="{key}"\r\n\r\n{value}\r\n'.encode('utf-8'))
    for file_name, data in references:
        kind = 'image/jpeg' if file_name.lower().endswith(('.jpg', '.jpeg')) else (
            'image/webp' if file_name.lower().endswith('.webp') else 'image/png')
        parts.append(f'--{boundary}\r\nContent-Disposition: form-data; name="image[]"; filename="{file_name}"\r\n'
                     f'Content-Type: {kind}\r\n\r\n'.encode('utf-8') + data + b'\r\n')
    parts.append(f'--{boundary}--\r\n'.encode('utf-8'))
    return b''.join(parts), f'multipart/form-data; boundary={boundary}'


def _error_from(status, body):
    try:
        error = json.loads(body).get('error') or {}
    except (ValueError, AttributeError):
        error = {}
    if isinstance(error, str):
        error = {'message': error}
    code = error.get('code') or error.get('type')
    message = redact(error.get('message') or body[:300])
    fatal = status in (401, 403) or code in FATAL_CODES or (status == 429 and code == 'insufficient_quota')
    if status == 403 and 'verif' in message.lower():
        message += ' (the organisation may need verifying in the OpenAI developer console before image models work)'
    return ApiError(f'OpenAI refused the image ({status}{", " + code if code else ""}): {message}', status, code, fatal)


def post(path, data, content_type, api_key, opener=urllib.request.urlopen, sleep=time.sleep):
    """POST to the API, retrying only rate limits and server errors. A timeout is not retried: OpenAI may already have
    made, and billed, that image."""
    attempts = len(RETRY_DELAYS_SECONDS) + 1
    for attempt in range(attempts):
        request = urllib.request.Request(f'{API}{path}', data=data, method='POST',
                                         headers={'Authorization': f'Bearer {api_key}', 'Content-Type': content_type})
        try:
            with opener(request, timeout=TIMEOUT_SECONDS) as response:
                return json.loads(response.read())
        except urllib.error.HTTPError as http_error:
            with http_error:
                error = _error_from(http_error.code, http_error.read().decode('utf-8', 'replace'))
            if http_error.code in RETRYABLE_STATUS and not error.fatal and attempt < attempts - 1:
                sleep(RETRY_DELAYS_SECONDS[attempt])
                continue
            raise error from None
        except (urllib.error.URLError, TimeoutError, OSError) as network:
            raise ApiError(f'no answer from OpenAI: {redact(network)}') from None
    raise ApiError('no answer from OpenAI')


def png_size(data):
    """Width and height from a PNG's header, or None if the bytes are not a PNG."""
    if len(data) < 24 or data[:8] != b'\x89PNG\r\n\x1a\n' or data[12:16] != b'IHDR':
        return None
    return list(struct.unpack('>II', data[16:24]))


def record_fields(req):
    """What the record of an OpenAI image says about how it was made."""
    fields = {
        'generator': f'OpenAI {model_of(req)} through the OpenAI image API (paid per image)',
        'engine': 'openai',
        'model': model_of(req),
        'seed_note': 'an attempt number naming the file; the API takes no seed, so a rerun gives a different image',
        'quality': settings(req)['quality'],
        'ai_disclosure': f'Made with generative AI: OpenAI {model_of(req)}, prompted by the Phobos art scripts.',
        'terms': TERMS_NOTE,
    }
    for key in ('background', 'moderation'):
        if settings(req)[key] is not None:
            fields[key] = settings(req)[key]
    return fields


def make_image(req, references, api_key, opener=urllib.request.urlopen, sleep=time.sleep, attempt=None):
    """One image. references: (file name, bytes) pairs, empty for a plain generation. Returns the PNG bytes and what the
    record keeps: the endpoint, the settings the API reports it used, the token counts and the cost. attempt is unused:
    the API takes no seed."""
    if references:
        data, content_type = edit_form(req, references)
        path = '/images/edits'
    else:
        data, content_type = json.dumps(generation_body(req)).encode('utf-8'), 'application/json'
        path = '/images/generations'
    reply = post(path, data, content_type, api_key, opener, sleep)
    images = [item.get('b64_json') for item in reply.get('data') or [] if item.get('b64_json')]
    if not images:
        raise ApiError('OpenAI answered without an image')
    usage = reply.get('usage')
    cost = cost_usd(usage)
    info = {'endpoint': path, 'usage': usage, 'cost_usd': round(cost, 4) if cost is not None else None,
            'cost_is_estimate': cost is None}
    for key in ('quality', 'size', 'background', 'output_format'):
        if reply.get(key) is not None:
            info[f'reported_{key}'] = reply[key]
    data = base64.b64decode(images[0])
    # Ostranauts' lesson: a provider does not always return the size asked for (2048 asked, 1254 returned). Record what
    # came back and say so when it differs, so no export assumes the requested size.
    info['returned_size'] = png_size(data)
    if info['returned_size'] and info['returned_size'] != [req['width'], req['height']]:
        info['size_note'] = f'asked for {req["width"]}x{req["height"]}, received {info["returned_size"][0]}x{info["returned_size"][1]}'
    return data, info
