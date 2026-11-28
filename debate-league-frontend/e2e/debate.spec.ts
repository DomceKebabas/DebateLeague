import { expect, test } from '@playwright/test';
import { newUser, refreshUntil, register, unique } from './helpers';

test('two players play one debate from sign-up to results', async ({ browser }) => {
  // Two separate browser contexts: two people, each with their own session.
  const ownerContext = await browser.newContext();
  const guestContext = await browser.newContext();
  const owner = await ownerContext.newPage();
  const guest = await guestContext.newPage();

  const ownerUser = newUser('owner');
  const guestUser = newUser('guest');
  const groupName = `Club ${unique()}`;
  const topic = `Tabs beat spaces ${unique()}`;

  await test.step('the owner signs up and creates a group', async () => {
    await register(owner, ownerUser);
    await owner.getByRole('button', { name: 'Create New Group' }).click();
    await owner.getByLabel('Group name').fill(groupName);
    await owner.getByRole('button', { name: 'Create Group' }).click();
    await expect(owner.getByRole('heading', { name: groupName })).toBeVisible();
  });

  let inviteCode = '';
  await test.step('the owner generates an invitation code', async () => {
    await owner.getByRole('button', { name: 'Invite Members' }).click();
    const codeField = owner.getByRole('textbox', { name: 'Invitation code' });
    await expect(codeField).not.toHaveValue('');
    inviteCode = await codeField.inputValue();
    await owner.keyboard.press('Escape');
    await expect(owner.getByRole('dialog')).toBeHidden();
  });

  await test.step('the guest signs up and joins through the invitation link', async () => {
    await register(guest, guestUser);
    await guest.goto(`/join/${encodeURIComponent(inviteCode)}`);
    await expect(guest).toHaveURL(/\/groups$/);
    await expect(guest.getByRole('heading', { name: groupName })).toBeVisible();
  });

  await test.step('both open the debate room; only the owner can start a debate', async () => {
    await owner.getByRole('button', { name: 'Enter Debate Room' }).click();
    await guest.getByRole('button', { name: 'Enter Debate Room' }).click();
    await expect(guest.getByText('Waiting for the group owner to start a debate.')).toBeVisible();
    await expect(guest.getByRole('button', { name: 'Create New Debate' })).toHaveCount(0);

    await owner.getByRole('button', { name: 'Create New Debate' }).click();
    await owner.getByLabel('Debate topic').fill(topic);
    await owner.getByRole('button', { name: 'Create Debate' }).click();
    await expect(owner.getByRole('heading', { name: topic })).toBeVisible();
  });

  await test.step('both vote on opposite sides', async () => {
    await owner.getByRole('button', { name: 'Vote PRO' }).click();
    await expect(owner.getByText('You voted:')).toBeVisible();

    await refreshUntil(guest, () => expect(guest.getByRole('button', { name: 'Vote CON' })).toBeVisible());
    await guest.getByRole('button', { name: 'Vote CON' }).click();
    await expect(guest.getByText('You voted:')).toBeVisible();
    // Players cannot build teams; only the owner sees the button.
    await expect(guest.getByRole('button', { name: /Create Teams/ })).toHaveCount(0);
  });

  await test.step('the owner creates the teams and starts the debate', async () => {
    await refreshUntil(owner, () =>
      expect(owner.getByRole('button', { name: 'Create Teams (2 votes)' })).toBeVisible()
    );
    await owner.getByRole('button', { name: 'Create Teams (2 votes)' }).click();
    await owner.getByRole('button', { name: 'Start Debate' }).click();
    await expect(owner.getByText('PRO Team')).toBeVisible();
    await expect(owner.getByText('CON Team')).toBeVisible();
  });

  const argue = async (page: typeof owner, text: string) => {
    await refreshUntil(page, () => expect(page.getByLabel('Your argument')).toBeVisible());
    await page.getByLabel('Your argument').fill(text);
    await page.getByRole('button', { name: 'Submit Argument' }).click();
    await expect(page.getByText(text)).toBeVisible();
  };

  await test.step('each player submits an argument in their turn', async () => {
    // PRO goes first; the guest waits until the turn moves on.
    await argue(owner, 'Tabs let every reader choose their own indentation width.');
    await argue(guest, 'Spaces render identically everywhere, so code looks as intended.');
  });

  await test.step('the AI result appears for both without a manual refresh', async () => {
    for (const page of [owner, guest]) {
      await expect(page.getByText('✅ Evaluated')).toBeVisible({ timeout: 30_000 });
      await expect(page.getByText('AI Analysis')).toBeVisible();
    }
  });

  await test.step('the leaderboard shows both players', async () => {
    await owner.getByRole('button', { name: 'Leaderboard' }).click();
    await expect(owner).toHaveURL(/\/groups\/\d+\/leaderboard$/);
    await expect(owner.getByText(ownerUser.username).first()).toBeVisible();
    await expect(owner.getByText(guestUser.username).first()).toBeVisible();
  });

  await ownerContext.close();
  await guestContext.close();
});

test('an invalid invitation link shows a message and a way back', async ({ page }) => {
  await register(page, newUser('solo'));
  await page.goto('/join/NOT-A-REAL-CODE');
  await expect(page.getByRole('link', { name: 'Go to my groups' })).toBeVisible();
  await page.getByRole('link', { name: 'Go to my groups' }).click();
  await expect(page).toHaveURL(/\/groups$/);
});

test('anonymous visitors are sent to the login page and back after signing in', async ({ page }) => {
  const user = newUser('back');
  await register(page, user);
  await page.getByRole('button', { name: 'Logout' }).click();
  await expect(page).toHaveURL(/\/login$/);

  await page.goto('/leaderboard');
  await expect(page).toHaveURL(/\/login$/);

  await page.getByLabel('Email').fill(user.email);
  await page.getByLabel('Password').fill('E2e-test-pw-12345');
  await page.getByRole('button', { name: 'Login' }).click();
  await expect(page).toHaveURL(/\/leaderboard$/);
});
