import React, { useCallback, useEffect } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import CheckInput from 'Components/Form/CheckInput';
import Icon from 'Components/Icon';
import { icons } from 'Helpers/Props';
import styles from 'Organize/OrganizePreviewRow.module.css';
import { CheckInputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import { RetagChange, RetagPreviewModel } from './useRetagPreview';

function formatValue(value?: string) {
  return value ? value : <Icon name={icons.BLOCKLIST} size={12} />;
}

interface RetagPreviewRowProps {
  id: number;
  path: string;
  changes: RetagChange[];
}

function RetagPreviewRow({ id, path, changes }: RetagPreviewRowProps) {
  const { toggleSelected, useIsSelected } = useSelect<RetagPreviewModel>();
  const isSelected = useIsSelected(id);

  const handleSelectedChange = useCallback(
    ({ value, shiftKey }: CheckInputChanged) => {
      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });
    },
    [id, toggleSelected]
  );

  useEffect(() => {
    toggleSelected({
      id,
      isSelected: true,
      shiftKey: false,
    });
  }, [id, toggleSelected]);

  return (
    <div className={styles.row}>
      <CheckInput
        containerClassName={styles.selectedContainer}
        name={id.toString()}
        ariaLabel={translate('SelectRow')}
        value={isSelected}
        onChange={handleSelectedChange}
      />

      <div>
        <span className={styles.path}>{path}</span>

        <DescriptionList>
          {changes.map(({ field, oldValue, newValue }) => (
            <DescriptionListItem
              key={field}
              title={field}
              data={
                <>
                  {formatValue(oldValue)}{' '}
                  <Icon name={icons.ARROW_RIGHT} size={12} />{' '}
                  {formatValue(newValue)}
                </>
              }
            />
          ))}
        </DescriptionList>
      </div>
    </div>
  );
}

export default RetagPreviewRow;
