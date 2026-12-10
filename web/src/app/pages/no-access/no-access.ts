import { Component } from '@angular/core';

/** Shown to signed-in users without the Admin role. */
@Component({
  selector: 'app-no-access',
  template: `
    <section class="card narrow">
      <h2>No access</h2>
      <p>Your account can sign in, but only Admin users can view allocation runs and replenishment previews.</p>
    </section>
  `,
})
export class NoAccess {}
