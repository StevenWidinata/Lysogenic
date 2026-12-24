/**
 * Makes the Lysogenic feedback form in your own Google account (Phase 24.1).
 * Paste this into a new project at https://script.google.com, press Run, and copy the address it prints
 * into Assets/_Project/Resources/feedback-link.txt. Each run makes a new form.
 */
function makeForm() {
  const form = FormApp.create('Lysogenic playtest')
    .setTitle('Lysogenic: what did you think?')
    .setDescription('About three minutes. Nothing here is required, and it doesn\'t ask who you are. Honest beats polite.')
    .setCollectEmail(false)
    .setConfirmationMessage('Thank you! This goes straight into what gets fixed next.');

  form.addMultipleChoiceItem().setTitle('How far did you get?').setChoiceValues([
    'I looked around but never got inside a cell',
    'I infected a cell or two',
    'I spread through the lungs but didn\'t beat the dust keeper',
    'I beat the dust keeper',
    'I took the lungs (the host coughed)',
    'I went on into the bloodstream',
  ]);
  form.addMultipleChoiceItem().setTitle('Why did you stop?').setChoiceValues([
    'I finished what there was',
    'I got stuck or didn\'t know what to do',
    'It was too hard',
    'I lost interest',
    'It ran badly or broke',
    'I ran out of time',
  ]).showOtherOption(true);
  form.addScaleItem().setTitle('How much fun was it?').setBounds(1, 5).setLabels('Not fun', 'A lot of fun');
  form.addScaleItem().setTitle('How hard was it?').setBounds(1, 5).setLabels('Far too easy', 'Far too hard');
  form.addParagraphTextItem().setTitle('Where were you confused or stuck?')
    .setHelpText('What were you trying to do, and what happened instead?');
  form.addParagraphTextItem().setTitle('What was the best moment?');
  form.addMultipleChoiceItem().setTitle('How did it run?').setChoiceValues([
    'Smoothly', 'It stuttered now and then', 'It was slow most of the time', 'It froze or crashed',
  ]);
  form.addMultipleChoiceItem().setTitle('Would you play the next organ, the heart?').setChoiceValues(['Yes', 'Maybe', 'No']);
  form.addParagraphTextItem().setTitle('Anything else?');
  const where = form.addTextItem().setTitle('Your game')
    .setHelpText('The game filled this in: how far you are and how it runs. Change or clear it if you like.');

  form.setPublished(true);

  // The word PROGRESS in this address is what the game swaps for the player's own line.
  const address = form.createResponse().withItemResponse(where.createResponse('PROGRESS')).toPrefilledUrl();
  Logger.log('Put this in Assets/_Project/Resources/feedback-link.txt:\n' + address);
  Logger.log('See the answers here:\n' + form.getEditUrl());
}
