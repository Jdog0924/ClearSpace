# Product Quality and Design Standard

This standard applies to future changes in this repository. It is a review checklist, not a claim that every item is already implemented.

## 1. Keep the product recognizable

- Preserve the project's own purpose, audience, and visual identity. Do not force every project into one template.
- Prefer a clear hierarchy, deliberate spacing, readable typography, restrained color, and a small number of purposeful components.
- Avoid generic AI-generated patterns used without a product reason: purple/blue gradients, gradient hero text, emoji headings, badge-above-every-heading layouts, repetitive three-card rows, decorative bento grids, glass cards, radial orbs, dot grids, terminal-window decoration, sparkle icons, and Lucide icons on every element.
- Do not default to Inter, Geist, or Space Grotesk simply because they are common. Choose typefaces for the project's character, readability, licensing, and performance.
- Avoid shadows on every surface, excessive corner rounding, rainbow accents, neon palettes, low-contrast dark themes, and animations on every hover.
- Do not use fake testimonials, fake reviews, invented customer counts, unsupported claims, fake urgency, false scarcity, or placeholder product demos presented as real.
- Keep headings and body copy specific. Use plain language. Do not rely on generic buzzwords or repetitive slogan formulas. Avoid em dashes.

## 2. Interaction and usability

- Use familiar navigation patterns unless the product has a strong reason to differ.
- Give each screen a clear primary task while keeping necessary secondary actions discoverable.
- Make important touch targets comfortable to use, including near the bottom of mobile screens when appropriate.
- Provide immediate, honest feedback after an action. Use loading states for real work, never fake progress or a progress bar that starts ahead of actual completion.
- Break genuinely long forms into manageable steps and show accurate progress.
- Keep button labels concise and unambiguous. Do not allow important labels to wrap unpredictably.
- Use easing that feels natural, avoid unnecessary motion, and group related transitions coherently.
- Apply behavioral psychology ethically: clarity, useful defaults, progress visibility, and genuine social proof are acceptable; manipulative FOMO, false scarcity, coercive loss framing, fake reciprocity, and dark patterns are not.

## 3. Accessibility and responsive behavior

- Aim for WCAG 2.2 AA.
- Preserve visible keyboard focus. Never remove focus indicators without an equally clear replacement.
- Use semantic HTML, correct heading order, labels for inputs, accessible names for icon-only controls, and useful alt text for meaningful images.
- Ensure keyboard access for forms, menus, dialogs, tabs, and custom controls.
- Check text and control contrast in every theme and state.
- Respect `prefers-reduced-motion`; avoid flashing content and motion that blocks use.
- Prevent horizontal page overflow at narrow widths. Test at approximately 320, 390, 768, and desktop widths.
- Reserve image/media dimensions to prevent layout shifts. Use SVG or explicit dimensions where appropriate.
- Test touch, keyboard, screen-reader semantics, zoom, and high-contrast modes where practical.

## 4. Performance and resilience

- Measure before adding animation or visual effects. Keep interactions responsive and adapt expensive effects to device capability.
- Avoid unbounded timers, animation loops, listeners, network retries, and memory growth. Clean up resources when views or components unmount.
- Test slow networks, failed requests, offline transitions, and empty/error states.
- Test interruption and recovery: incoming calls/overlays, app switching, browser back, background suspension, reloads, device sleep, low-power conditions, interrupted uploads/saves, and returning after a long pause.
- Persist only what should persist, handle corrupt or stale local state safely, and never treat browser storage as an authorization boundary.

## 5. Security engineering

- Enforce authentication and authorization on the server for every protected resource and action. Never rely on hidden UI controls or client-supplied roles/IDs.
- Test IDOR/BOLA by changing resource identifiers and verifying that another user's records remain inaccessible.
- Keep API keys and secrets server-side. Check repository history, build output, source maps, logs, and browser network traffic for accidental exposure.
- Validate inputs with strict schemas, length and size limits, allowlists, and safe error handling.
- Prevent XSS by avoiding unsafe HTML insertion and escaping untrusted output. Use parameterized database queries and verify database row-level policies.
- Protect uploads with size limits, content-type and file-signature checks, safe filenames, storage isolation, and malware scanning where appropriate. Never trust extensions alone.
- Use secure session cookies, CSRF/origin protections, rate limits, abuse monitoring, timeouts, and request budgets appropriate to the deployment.
- Treat AI prompts, retrieved documents, uploads, and model output as untrusted. Use explicit tool allowlists and approval gates. Never allow prompt text alone to authorize actions or code execution.
- For payments, calculate prices on the server, reject negative/zero quantities, verify signed provider webhooks, use idempotency, prevent coupon/reward replay, and never trust client payment success.
- Do not run untrusted generated code on the application host.

## 6. Privacy and legal readiness

- Maintain a data inventory: what is collected, why, where it is stored, who receives it, how long it is retained, and how it is deleted.
- Collect only what is needed. Make optional fields genuinely optional and avoid collecting sensitive information without a defined need.
- Review analytics, session replay, cookies, third-party embeds, maps, fonts, image hosts, email vendors, and payment providers. Disclose material third-party processing and obtain consent where applicable.
- Prefer locally hosted assets when licensing permits and it materially reduces third-party requests.
- Add a privacy notice, terms, cookie notice/consent, refund/renewal terms, and form disclosures only when applicable to the actual product, jurisdiction, and data practices. Do not publish generic or fabricated legal text as if reviewed by counsel.
- Provide accurate business identity and contact details when legally required. Never invent them.
- Check image, font, dataset, and other asset licenses and attribution requirements.
- Remove unsupported claims and fake reviews. Make pricing, recurring billing, cancellation, and refund terms clear before purchase.
- Have qualified counsel review launch-critical questions. This checklist is not legal advice and cannot guarantee compliance.

## 7. Release gate

Before merging a material change:

- Run the project's formatter, linter, type checker, tests, and production build where available.
- Add regression tests for each fixed defect and security boundary.
- Review the diff for secrets, debug endpoints, accidental personal data, and unrelated changes.
- Verify desktop and mobile rendering, keyboard focus, console/network errors, and the main user journey.
- Keep unresolved high-severity security, privacy, payment, and data-loss risks documented and block production launch when appropriate.
