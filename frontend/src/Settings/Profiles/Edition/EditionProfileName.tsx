import React from 'react';
import translate from 'Utilities/String/translate';
import {
  MANUAL_EDITION_PROFILE_ID,
  useEditionProfile,
} from './useEditionProfiles';

interface EditionProfileNameProps {
  editionProfileId: number;
}

function EditionProfileName({ editionProfileId }: EditionProfileNameProps) {
  const editionProfile = useEditionProfile(editionProfileId);

  if (editionProfileId === MANUAL_EDITION_PROFILE_ID) {
    return <span>{translate('Manual')}</span>;
  }

  return <span>{editionProfile?.name ?? translate('Unknown')}</span>;
}

export default EditionProfileName;
