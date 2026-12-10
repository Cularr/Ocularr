import React from 'react';
import Icon from 'Components/Icon';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './HiddenEditionsIcon.module.css';

interface HiddenEditionsIconProps {
  count?: number;
}

function HiddenEditionsIcon({ count = 0 }: HiddenEditionsIconProps) {
  if (!count) {
    return null;
  }

  return (
    <Icon
      titleWrapperClassName={styles.wrapper}
      name={icons.EDITIONS}
      size={12}
      title={translate('HiddenEditions')}
    />
  );
}

export default HiddenEditionsIcon;
