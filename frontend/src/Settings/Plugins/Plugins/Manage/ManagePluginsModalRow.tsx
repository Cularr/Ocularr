import React, { useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import Label from 'Components/Label';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableSelectCell from 'Components/Table/Cells/TableSelectCell';
import Column from 'Components/Table/Column';
import TableRow from 'Components/Table/TableRow';
import { kinds } from 'Helpers/Props';
import { PluginModel, PluginState } from 'Settings/Plugins/usePlugins';
import { SelectStateInputProps } from 'typings/props';
import translate from 'Utilities/String/translate';
import getPluginStateLabel from '../getPluginStateLabel';
import styles from './ManagePluginsModalRow.module.css';

interface ManagePluginsModalRowProps {
  id: number;
  name: string;
  state: PluginState;
  installedVersion?: string;
  sourceName?: string;
  unknownSource: boolean;
  autoUpdate: boolean;
  columns: Column[];
}

function ManagePluginsModalRow(props: ManagePluginsModalRowProps) {
  const {
    id,
    name,
    state,
    installedVersion,
    sourceName,
    unknownSource,
    autoUpdate,
  } = props;

  const { toggleSelected, useIsSelected } = useSelect<PluginModel>();
  const isSelected = useIsSelected(id);

  const onSelectedChangeWrapper = useCallback(
    ({ id, value, shiftKey }: SelectStateInputProps) => {
      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });
    },
    [toggleSelected]
  );

  return (
    <TableRow>
      <TableSelectCell
        id={id}
        isSelected={isSelected}
        onSelectedChange={onSelectedChangeWrapper}
      />

      <TableRowCell className={styles.name}>{name}</TableRowCell>

      <TableRowCell className={styles.state}>
        {getPluginStateLabel(state)}
      </TableRowCell>

      <TableRowCell className={styles.installedVersion}>
        {installedVersion}
      </TableRowCell>

      <TableRowCell className={styles.sourceName}>
        {unknownSource ? translate('UnknownSource') : sourceName}
      </TableRowCell>

      <TableRowCell className={styles.autoUpdate}>
        <Label
          kind={autoUpdate ? kinds.SUCCESS : kinds.DISABLED}
          outline={!autoUpdate}
        >
          {autoUpdate ? translate('Yes') : translate('No')}
        </Label>
      </TableRowCell>
    </TableRow>
  );
}

export default ManagePluginsModalRow;
