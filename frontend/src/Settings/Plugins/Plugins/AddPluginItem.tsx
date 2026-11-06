import React, { useCallback } from 'react';
import Card from 'Components/Card';
import { SelectedSchema } from 'Settings/useProviderSchema';
import translate from 'Utilities/String/translate';
import styles from './AddPluginItem.module.css';

interface AddPluginItemProps {
  implementation: string;
  implementationName: string;
  owner?: string;
  sourceName?: string;
  onPluginSelect: (selectedSchema: SelectedSchema) => void;
}

function AddPluginItem({
  implementation,
  implementationName,
  owner,
  sourceName,
  onPluginSelect,
}: AddPluginItemProps) {
  const handlePluginSelect = useCallback(() => {
    onPluginSelect({ implementation, implementationName });
  }, [implementation, implementationName, onPluginSelect]);

  return (
    <Card
      className={styles.plugin}
      overlayClassName={styles.overlay}
      overlayContent={true}
      aria-label={translate('AddPluginImplementation', {
        implementationName,
      })}
      onPress={handlePluginSelect}
    >
      <div className={styles.name}>{implementationName}</div>

      <div className={styles.details}>
        {owner} · {sourceName}
      </div>
    </Card>
  );
}

export default AddPluginItem;
