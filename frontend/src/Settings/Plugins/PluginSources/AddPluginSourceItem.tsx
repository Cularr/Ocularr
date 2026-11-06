import React, { useCallback } from 'react';
import Card from 'Components/Card';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import { icons } from 'Helpers/Props';
import { SelectedSchema } from 'Settings/useProviderSchema';
import translate from 'Utilities/String/translate';
import styles from './AddPluginSourceItem.module.css';

interface AddPluginSourceItemProps {
  implementation: string;
  implementationName: string;
  infoLink: string;
  onPluginSourceSelect: (selectedSchema: SelectedSchema) => void;
}

function AddPluginSourceItem({
  implementation,
  implementationName,
  infoLink,
  onPluginSourceSelect,
}: AddPluginSourceItemProps) {
  const handlePluginSourceSelect = useCallback(() => {
    onPluginSourceSelect({ implementation, implementationName });
  }, [implementation, implementationName, onPluginSourceSelect]);

  return (
    <Card
      className={styles.pluginSource}
      overlayClassName={styles.overlay}
      overlayContent={true}
      aria-label={translate('AddPluginSourceImplementation', {
        implementationName,
      })}
      onPress={handlePluginSourceSelect}
    >
      <div className={styles.name}>{implementationName}</div>

      <div className={styles.actions}>
        <Link
          className={styles.infoLink}
          to={infoLink}
          title={translate('MoreInfo')}
          aria-label={translate('MoreInfo')}
        >
          <Icon name={icons.INFO} size={18} />
        </Link>
      </div>
    </Card>
  );
}

export default AddPluginSourceItem;
